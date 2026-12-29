using System;

namespace MedievalLife.Core.Networking
{
    public enum NetworkErrorCode : ushort
    {
        None = 0,
        Unknown = 1,
        Unauthorized = 2,
        PlayerNotFound = 3,
        PlayerOffline = 4,
        RateLimited = 5,
        InvalidInput = 6,
        SelfAction = 7,
        AlreadyExists = 8,
        NotFound = 9,
        LimitReached = 10,
        PrivacyBlocked = 11,
        Blocked = 12,
        Conflict = 13,
        SessionFull = 14
    }

    /// <summary>
    /// Standardized server-authoritative result carrying a localization MessageKey and optional format args.
    /// Avoids hardcoding player-facing strings inside networking or business logic.
    /// </summary>
    [Serializable]
    public struct ServerResult
    {
        public bool Success;
        public NetworkErrorCode ErrorCode;
        public string MessageKey;
        public string[] MessageArgs;

        public static ServerResult Ok(string messageKey = "common.ok", params string[] args)
        {
            return new ServerResult
            {
                Success = true,
                ErrorCode = NetworkErrorCode.None,
                MessageKey = messageKey,
                MessageArgs = args
            };
        }

        public static ServerResult Fail(NetworkErrorCode code, string messageKey, params string[] args)
        {
            return new ServerResult
            {
                Success = false,
                ErrorCode = code,
                MessageKey = messageKey,
                MessageArgs = args
            };
        }
    }

    [Serializable]
    public struct ServerResult<T>
    {
        public bool Success;
        public NetworkErrorCode ErrorCode;
        public string MessageKey;
        public string[] MessageArgs;
        public T Value;

        public static ServerResult<T> Ok(T value, string messageKey = "common.ok", params string[] args)
        {
            return new ServerResult<T>
            {
                Success = true,
                ErrorCode = NetworkErrorCode.None,
                MessageKey = messageKey,
                MessageArgs = args,
                Value = value
            };
        }

        public static ServerResult<T> Fail(NetworkErrorCode code, string messageKey, params string[] args)
        {
            return new ServerResult<T>
            {
                Success = false,
                ErrorCode = code,
                MessageKey = messageKey,
                MessageArgs = args,
                Value = default(T)
            };
        }
    }
}
