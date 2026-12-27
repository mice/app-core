using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public static partial class UWRHttpUtils
{
    public sealed class HttpRequestInfo : CustomYieldInstruction
    {
        public string url { get; }
        public object asset { get; private set; }
        public int state { get; private set; }
        public long responseCode { get; private set; }
        public string error { get; private set; }

        private bool _finished;
        private Action<int, object> _callback;

        internal HttpRequestInfo(string url)
        {
            this.url = url;
        }

        internal void Suc(object value)
        {
            Complete(SuccessState, value, 0, null);
        }

        internal void Suc(object value, long responseCode)
        {
            Complete(SuccessState, value, responseCode, null);
        }

        internal void Fail(int failureState)
        {
            Complete(failureState, null, 0, null);
        }

        internal void Fail(int failureState, long responseCode, string error)
        {
            Complete(failureState, null, responseCode, error);
        }

        internal bool IsFinished => _finished;

        internal void SetCallback(Action<int, object> callback)
        {
            _callback = callback;
        }

        internal void Begin()
        {
            if (!_finished)
            {
                state = InProgressState;
                responseCode = 0;
                error = null;
            }
        }

        private void Complete(int completionState, object value, long responseCode, string error)
        {
            if (_finished)
            {
                return;
            }

            state = completionState;
            asset = value;
            this.responseCode = responseCode;
            this.error = error;
            _finished = true;

            var callback = _callback;
            _callback = null;
            if (callback == null)
            {
                return;
            }

            try
            {
                callback(state, asset);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        public override bool keepWaiting => !_finished;

        // Completed requests are terminal; resetting one must not make it wait forever again.
        public override void Reset()
        {
        }
    }

    public static HttpRequestInfo GetTexture(string url, Action<int, Texture2D> completeCallBack)
    {
        var info = CreateInfo(url);
        var command = CreateCommand<Texture2D>(completeCallBack);
        info.SetCallback(command.Callback);

        if (!ValidateUrl(info))
        {
            return info;
        }

        Start(RequestKind.Texture, info);
        return info;
    }

    public static HttpRequestInfo GetText(string url, Action<int, string> completeCallBack)
    {
        var info = CreateInfo(url);
        var command = CreateCommand<string>(completeCallBack);
        info.SetCallback(command.Callback);

        if (!ValidateUrl(info))
        {
            return info;
        }

        Start(RequestKind.Text, info);
        return info;
    }

    public static HttpRequestInfo GetBinary(string url, Action<int, byte[]> completeCallBack)
    {
        var info = CreateInfo(url);
        var command = CreateCommand<byte[]>(completeCallBack);
        info.SetCallback(command.Callback);

        if (!ValidateUrl(info))
        {
            return info;
        }

        Start(RequestKind.Binary, info);
        return info;
    }

    public static HttpRequestInfo GetAssetBundle(string url, Action<int, AssetBundle> completeCallBack)
    {
        var info = CreateInfo(url);
        var command = CreateCommand<AssetBundle>(completeCallBack);
        info.SetCallback(command.Callback);

        if (!ValidateUrl(info))
        {
            return info;
        }

        Start(RequestKind.AssetBundle, info);
        return info;
    }

    public static HttpRequestInfo Post(string url, Dictionary<string, string> dict, Action<int, string> completeCallBack)
    {
        var info = CreateInfo(url);
        var command = CreateCommand<string>(completeCallBack);
        info.SetCallback(command.Callback);

        if (!ValidateUrl(info) || dict == null)
        {
            if (dict == null)
            {
                info.Fail(RuntimeFailureState, 0, "POST form data cannot be null.");
            }
            return info;
        }

        Start(RequestKind.Post, info, dict);
        return info;
    }

    public static HttpRequestInfo UpLoad(string url, byte[] data, string fileName, string fieldName, Action<int, string> completeCallBack)
    {
        var info = CreateInfo(url);
        var command = CreateCommand<string>(completeCallBack);
        info.SetCallback(command.Callback);

        if (!ValidateUrl(info))
        {
            return info;
        }

        if (data == null || string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(fieldName))
        {
            info.Fail(RuntimeFailureState, 0, "Upload data, file name, and field name are required.");
            return info;
        }

        Start(RequestKind.Upload, info, null, data, fileName, fieldName);
        return info;
    }

    private static HttpRequestInfo CreateInfo(string url)
    {
        return new HttpRequestInfo(url);
    }

    private static bool ValidateUrl(HttpRequestInfo info)
    {
        if (!string.IsNullOrWhiteSpace(info.url))
        {
            return true;
        }

        info.Fail(RuntimeFailureState, 0, "A non-empty URL is required.");
        return false;
    }

    private static UnityWebRequest CreateGetRequest(string url)
    {
        return new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET);
    }

    private static void LoadBinaryResponse(UnityWebRequest uwr, HttpRequestInfo info)
    {
        var handler = GetHandler<DownloadHandlerBuffer>(uwr, info, "The response handler is not a binary buffer.");
        if (handler != null)
        {
            CompletePayload(info, uwr, handler.data, "The response did not contain binary data.");
        }
    }

    private static void LoadAssetBundleResponse(UnityWebRequest uwr, HttpRequestInfo info)
    {
        var handler = GetHandler<DownloadHandlerAssetBundle>(uwr, info, "The response handler is not an AssetBundle handler.");
        if (handler != null)
        {
            CompletePayload(info, uwr, handler.assetBundle, "The response did not contain an AssetBundle.");
        }
    }

    private static void LoadTextResponse(UnityWebRequest uwr, HttpRequestInfo info)
    {
        var handler = GetHandler<DownloadHandlerBuffer>(uwr, info, "The response handler is not a text buffer.");
        if (handler != null)
        {
            CompletePayload(info, uwr, handler.text, "The response did not contain text data.");
        }
    }

    private static void LoadTextureResponse(UnityWebRequest uwr, HttpRequestInfo info)
    {
        var handler = GetHandler<DownloadHandlerTexture>(uwr, info, "The response handler is not a texture handler.");
        if (handler != null)
        {
            CompletePayload(info, uwr, handler.texture, "The response did not contain a valid texture.");
        }
    }

    private static long GetResponseCode(UnityWebRequest uwr)
    {
        return uwr != null && uwr.responseCode > 0 ? uwr.responseCode : 0;
    }

    private static void Start(RequestKind requestKind, HttpRequestInfo info, Dictionary<string, string> formData = null, byte[] uploadData = null, string fileName = null, string fieldName = null)
    {
        var operation = DataFactory.Get<RequestOperation>();
        try
        {
            operation.Configure(requestKind, info, formData, uploadData, fileName, fieldName);
            info.Begin();
            CoroutineRunner.Start(LoadUWR(operation));
        }
        catch (Exception exception)
        {
            DataFactory.Release(operation);
            CompleteFailure(info, null, RuntimeFailureState, GetExceptionMessage(exception, "The request could not be started."));
        }
    }
}
