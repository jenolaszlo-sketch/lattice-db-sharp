namespace LatticeDbSharp.Interop;

internal enum NativeErrorCode
{
    Ok = 0,
    Error = -1,
    Io = -2,
    Corruption = -3,
    NotFound = -4,
    AlreadyExists = -5,
    InvalidArgument = -6,
    TransactionAborted = -7,
    LockTimeout = -8,
    ReadOnly = -9,
    Full = -10,
    VersionMismatch = -11,
    Checksum = -12,
    OutOfMemory = -13,
    Unsupported = -14,
    ValueTooLarge = -15,
    DatabaseLocked = -16,

    // CDC v1 error codes (distinct from lattice_error domain)
    CdcEmpty = 1,
    CdcNone = 2,
    CdcArgument = -1,
    CdcUnsupported = -2,
    CdcDisabled = -3,
    CdcUnenrolled = -4,
    CdcGap = -5,
    CdcPosition = -6,
    CdcSize = -7,
    CdcMissingAnchor = -8,
    CdcMismatch = -9,
    CdcHistory = -10,
    CdcCorrupt = -11,
    CdcBusy = -12,
    CdcReadOnly = -13,
    CdcIo = -14,
    CdcMemory = -15,
    CdcProtocol = -16,
}

internal enum NativeTransactionMode
{
    ReadOnly = 0,
    ReadWrite = 1,
}
