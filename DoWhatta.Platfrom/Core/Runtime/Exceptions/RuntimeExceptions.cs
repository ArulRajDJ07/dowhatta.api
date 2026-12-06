using System.Runtime.Serialization;

namespace DoWhatta.Platform.Core.Runtime.Exceptions
{
    [Serializable]
    public sealed class SnapshotNotFoundException : Exception
    {
        public SnapshotNotFoundException(string message) : base(message) { }
        private SnapshotNotFoundException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    public sealed class SnapshotValidationException : Exception
    {
        public SnapshotValidationException(string message) : base(message) { }
        private SnapshotValidationException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    /// <summary>The user's roles open nothing on the asked platform (403).</summary>
    [Serializable]
    public sealed class RuntimeAccessDeniedException : Exception
    {
        public RuntimeAccessDeniedException(string message) : base(message) { }
        private RuntimeAccessDeniedException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }

    [Serializable]
    public sealed class RuntimePolicyViolationException : Exception
    {
        public RuntimePolicyViolationException(string message) : base(message) { }
        private RuntimePolicyViolationException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }
}