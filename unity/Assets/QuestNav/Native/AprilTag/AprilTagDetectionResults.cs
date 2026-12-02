using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace QuestNav.Native.AprilTag
{
    public unsafe class AprilTagDetectionResults : IDisposable, IEnumerable<AprilTagDetection>
    {
        internal ZArrayNative* Handle { get; private set; }
        private AprilTagDetectionNative* napaDetectionsPtr;
        private readonly bool isNapaOwned;
        private readonly bool ownsMemory;

        private bool disposed;
        internal bool IsDisposed => disposed;

        public int NumberOfDetections { get; private set; }

        public AprilTagDetectionResults(ZArrayNative* handle)
        {
            Handle = handle;
            isNapaOwned = false;
            NumberOfDetections = AprilTagNatives.zarray_size(handle);
        }

        internal AprilTagDetectionResults(AprilTagDetectionNative* napaBuffer, int count, bool ownsMemory = true)
        {
            napaDetectionsPtr = napaBuffer;
            isNapaOwned = true;
            this.ownsMemory = ownsMemory;
            NumberOfDetections = count;
        }

        public AprilTagDetection GetDetection(int idx)
        {
            ThrowIfDisposed();
            if (idx < 0 || idx >= NumberOfDetections)
            {
                throw new IndexOutOfRangeException(
                    $"Attempted to access AprilTagDetection out of bounds {idx} for length {NumberOfDetections}"
                );
            }

            if (isNapaOwned)
            {
                return new AprilTagDetection(&napaDetectionsPtr[idx], this);
            }

            AprilTagNatives.zarray_get(Handle, idx, out var ptr);
            return new AprilTagDetection((AprilTagDetectionNative*)ptr, this);
        }

        public IEnumerator<AprilTagDetection> GetEnumerator()
        {
            ThrowIfDisposed();
            for (int i = 0; i < NumberOfDetections; i++)
            {
                yield return GetDetection(i);
            }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        public void Dispose()
        {
            if (!disposed)
            {
                if (isNapaOwned)
                {
                    if (ownsMemory && napaDetectionsPtr != null)
                    {
                        Marshal.FreeHGlobal((IntPtr)napaDetectionsPtr);
                        napaDetectionsPtr = null;
                    }
                }
                else if (Handle != null)
                {
                    AprilTagNatives.apriltag_detections_destroy(Handle);
                    Handle = null;
                }
                disposed = true;
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(AprilTagDetectionResults));
        }
    }
}