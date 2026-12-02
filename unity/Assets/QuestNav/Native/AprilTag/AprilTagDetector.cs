using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace QuestNav.Native.AprilTag
{
    public unsafe class AprilTagDetector : IDisposable
    {
        private IntPtr napaHandle;
        private NapaNatives.NapaParams napaParams;
        private readonly NapaNatives.NapaDetection[] detectionBuffer = new NapaNatives.NapaDetection[64];
        private readonly List<AprilTagFamily> tagFamilies = new List<AprilTagFamily>();

        // Reusable unmanaged buffer to avoid per-frame AllocHGlobal overhead
        private AprilTagDetectionNative* reusableNativeArray = null;
        private int allocatedNativeCapacity = 0;

        private bool disposed;

        public AprilTagDetector(
            int threadCount = 1,
            float quadDecimate = 2.0f,
            float quadSigma = 0.0f,
            bool refineEdges = true,
            double decodeSharpening = 0.25,
            bool debug = false
        )
        {
            napaHandle = NapaNatives.napa_create();
            if (napaHandle == IntPtr.Zero)
                throw new InvalidOperationException("Failed to create NAPA detector");

            napaParams = NapaNatives.NapaParams.Default;

            // Map configuration to parameters if supported by your struct
            ThreadCount = threadCount;
            QuadDecimate = quadDecimate;
            QuadSigma = quadSigma;
            RefineEdges = refineEdges;
            DecodeSharpening = decodeSharpening;
            Debug = debug;

            UnityEngine.Debug.Log("NAPA Vision Engine initialized successfully (libnapa.so loaded)");
        }

        // Map these properties to napaParams if libnapa expects them in the struct
        public int ThreadCount { get; set; }
        public float QuadDecimate { get; set; }
        public float QuadSigma { get; set; }
        public bool RefineEdges { get; set; }

        public double DecodeSharpening
        {
            get => napaParams.sharpening_x100 / 100.0;
            set => napaParams.sharpening_x100 = Math.Clamp((int)Math.Round(value * 100.0), 0, 100);
        }

        public bool Debug { get; set; }
        public uint LastFrameEdges => 0;
        public uint LastFrameSegments => 0;
        public uint LastFrameQuads => 0;

        public void AddFamily(AprilTagFamily family)
        {
            ThrowIfDisposed();
            if (family == null) throw new ArgumentNullException(nameof(family));

            napaParams.max_hamming = 2;
            tagFamilies.Add(family);
        }

        public void AddFamily(AprilTagFamily family, int bitsCorrected)
        {
            ThrowIfDisposed();
            if (family == null) throw new ArgumentNullException(nameof(family));

            napaParams.max_hamming = Math.Clamp(bitsCorrected, 0, 3);
            tagFamilies.Add(family);
        }

        public void RemoveFamily(AprilTagFamily family)
        {
            ThrowIfDisposed();
            if (family == null) throw new ArgumentNullException(nameof(family));
            tagFamilies.Remove(family);
        }

        public void RemoveAllFamilies()
        {
            ThrowIfDisposed();
            tagFamilies.Clear();
        }

        public AprilTagDetectionResults Detect(ImageU8 image)
        {
            ThrowIfDisposed();
            if (image == null) throw new ArgumentNullException(nameof(image));

            ImageU8Native* imgPtr = image.Handle;
            int count = NapaNatives.napa_detect(
                napaHandle,
                (byte*)imgPtr->buf,
                imgPtr->width,
                imgPtr->height,
                imgPtr->stride,
                ref napaParams,
                detectionBuffer,
                detectionBuffer.Length
            );

            if (count <= 0)
            {
                return new AprilTagDetectionResults((AprilTagDetectionNative*)null, 0);
            }

            int structSize = sizeof(AprilTagDetectionNative);

            // Ensure reusable buffer capacity
            if (count > allocatedNativeCapacity)
            {
                if (reusableNativeArray != null)
                {
                    Marshal.FreeHGlobal((IntPtr)reusableNativeArray);
                }
                allocatedNativeCapacity = count;
                reusableNativeArray = (AprilTagDetectionNative*)Marshal.AllocHGlobal(structSize * allocatedNativeCapacity);
            }

            IntPtr familyPtr = tagFamilies.Count > 0 ? (IntPtr)tagFamilies[0].Handle : IntPtr.Zero;

            for (int i = 0; i < count; i++)
            {
                NapaNatives.NapaDetection src = detectionBuffer[i];
                AprilTagDetectionNative* dst = &reusableNativeArray[i];
                *dst = default;

                dst->family = familyPtr;
                dst->id = src.id;
                dst->hamming = src.hamming;
                dst->decision_margin = src.decision_margin;

                dst->corner0 = new Point2D { x = src.corners[0], y = src.corners[1] };
                dst->corner1 = new Point2D { x = src.corners[2], y = src.corners[3] };
                dst->corner2 = new Point2D { x = src.corners[4], y = src.corners[5] };
                dst->corner3 = new Point2D { x = src.corners[6], y = src.corners[7] };

                dst->center = new Point2D
                {
                    x = (src.corners[0] + src.corners[2] + src.corners[4] + src.corners[6]) * 0.25,
                    y = (src.corners[1] + src.corners[3] + src.corners[5] + src.corners[7]) * 0.25
                };
            }

            // Note: If buffer is reused, ensure consumers copy results or process them before the next Detect() call
            return new AprilTagDetectionResults(reusableNativeArray, count, ownsMemory: false);
        }

        private void ThrowIfDisposed()
        {
            if (disposed) throw new ObjectDisposedException(nameof(AprilTagDetector));
        }

        public void Dispose()
        {
            if (!disposed)
            {
                if (napaHandle != IntPtr.Zero)
                {
                    NapaNatives.napa_destroy(napaHandle);
                    napaHandle = IntPtr.Zero;
                }

                if (reusableNativeArray != null)
                {
                    Marshal.FreeHGlobal((IntPtr)reusableNativeArray);
                    reusableNativeArray = null;
                }

                foreach (var tagFamily in tagFamilies)
                {
                    tagFamily.Dispose();
                }
                tagFamilies.Clear();

                disposed = true;
            }
        }
    }
}