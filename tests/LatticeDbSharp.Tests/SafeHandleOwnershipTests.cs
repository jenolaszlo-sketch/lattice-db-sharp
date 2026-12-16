using System;
using System.Runtime.InteropServices;
using Xunit;

public class SafeHandleOwnershipTests
{
    [Fact]
    public void SafeHandle_OwnsHandleTrue_Dispose_Calls_ReleaseHandle()
    {
        var releaseCount = 0;
        var handle = new TestSafeHandle(() => releaseCount++, ownsHandle: true);
        
        // Dispose should call ReleaseHandle with ownsHandle:true
        handle.Dispose();
        
        Assert.Equal(1, releaseCount);
    }

    [Fact]
    public void SafeHandle_OwnsHandleTrue_Dispose_Twice_Calls_ReleaseHandle_Once()
    {
        var releaseCount = 0;
        var handle = new TestSafeHandle(() => releaseCount++, ownsHandle: true);
        
        handle.Dispose();
        handle.Dispose(); // Second dispose should not call ReleaseHandle again
        
        Assert.Equal(1, releaseCount);
    }

    [Fact]
    public void SafeHandle_OwnsHandleFalse_Dispose_DoesNotCall_ReleaseHandle()
    {
        var releaseCount = 0;
        var handle = new TestSafeHandle(() => releaseCount++, ownsHandle: false);
        
        // Dispose should NOT call ReleaseHandle with ownsHandle:false
        handle.Dispose();
        
        Assert.Equal(0, releaseCount);
    }

    private sealed class TestSafeHandle : SafeHandle
    {
        private readonly Action _onRelease;
        
        public TestSafeHandle(Action onRelease, bool ownsHandle = false) 
            : base(IntPtr.Zero, ownsHandle)
        {
            _onRelease = onRelease;
            SetHandle(new IntPtr(42)); // Non-zero handle to trigger ReleaseHandle
        }

        public override bool IsInvalid => handle == IntPtr.Zero;

        protected override bool ReleaseHandle()
        {
            _onRelease();
            return true;
        }
    }
}