using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public static partial class UWRHttpUtils
{
    private const int SuccessState = 0;
    private const int InProgressState = 1;
    private const int PayloadFailureState = -1;
    private const int RequestFailureState = -2;
    private const int RuntimeFailureState = -3;
    private const int RequestTimeoutSeconds = 15;
    private const int MaxRetries = 2;
    private const float RetryBackoffStepSeconds = 1f;

    private enum RequestKind
    {
        Texture,
        Text,
        Binary,
        AssetBundle,
        Post,
        Upload
    }

    private sealed class RequestCommand<T> : DataFactory.IResetable
    {
        private Action<int, T> _completeCallback;
        public Action<int, object> Callback { get; }

        public RequestCommand()
        {
            Callback = Execute;
        }

        public void Configure(Action<int, T> completeCallback)
        {
            _completeCallback = completeCallback;
        }

        private void Execute(int state, object value)
        {
            try
            {
                if (_completeCallback == null)
                {
                    return;
                }

                if (state == SuccessState && value is T typedValue)
                {
                    _completeCallback(state, typedValue);
                }
                else
                {
                    _completeCallback(state == SuccessState ? PayloadFailureState : state, default(T));
                }
            }
            finally
            {
                DataFactory.Release(this);
            }
        }

        public void Reset()
        {
            _completeCallback = null;
        }
    }

    private sealed class RequestOperation : DataFactory.IResetable
    {
        private RequestKind _requestKind;
        private string _url;
        private Dictionary<string, string> _formData;
        private byte[] _uploadData;
        private string _fileName;
        private string _fieldName;
        private WaitForSecondsRealtime _retryWait;
        private HttpRequestInfo _info;
        private bool _shouldRetry;

        public HttpRequestInfo Info => _info;
        public bool ShouldRetry
        {
            get => _shouldRetry;
            set => _shouldRetry = value;
        }

        public RequestOperation()
        {
        }

        public void Configure(RequestKind requestKind, HttpRequestInfo info, Dictionary<string, string> formData, byte[] uploadData, string fileName, string fieldName)
        {
            _requestKind = requestKind;
            _url = info.url;
            _info = info;
            _shouldRetry = false;

            if (formData != null)
            {
                _formData = DataFactory.GetDictionary<string, string>();
                foreach (var pair in formData)
                {
                    _formData[pair.Key] = pair.Value;
                }
            }

            if (uploadData != null)
            {
                _uploadData = new byte[uploadData.Length];
                Buffer.BlockCopy(uploadData, 0, _uploadData, 0, uploadData.Length);
            }

            _fileName = fileName;
            _fieldName = fieldName;
        }

        public void Reset()
        {
            if (_formData != null)
            {
                DataFactory.Release(_formData);
            }

            _requestKind = default(RequestKind);
            _url = null;
            _formData = null;
            _uploadData = null;
            _fileName = null;
            _fieldName = null;
            _retryWait?.Reset();
            _info = null;
            _shouldRetry = false;
        }

        public WaitForSecondsRealtime GetRetryWait()
        {
            if (_retryWait == null)
            {
                _retryWait = new WaitForSecondsRealtime(RetryBackoffStepSeconds);
            }
            else
            {
                _retryWait.waitTime = RetryBackoffStepSeconds;
                _retryWait.Reset();
            }

            return _retryWait;
        }

        public UnityWebRequest CreateRequest()
        {
            UnityWebRequest request = null;
            try
            {
                switch (_requestKind)
                {
                    case RequestKind.Texture:
                        request = CreateGetRequest(_url);
                        request.downloadHandler = new DownloadHandlerTexture();
                        break;
                    case RequestKind.Text:
                    case RequestKind.Binary:
                        request = CreateGetRequest(_url);
                        request.downloadHandler = new DownloadHandlerBuffer();
                        break;
                    case RequestKind.AssetBundle:
                        request = CreateGetRequest(_url);
                        request.downloadHandler = new DownloadHandlerAssetBundle(_url, 0);
                        break;
                    case RequestKind.Post:
                        request = UnityWebRequest.Post(_url, _formData);
                        break;
                    case RequestKind.Upload:
                    {
                        var wwwForm = new WWWForm();
                        wwwForm.AddBinaryData(_fieldName, _uploadData, _fileName);
                        request = UnityWebRequest.Post(_url, wwwForm);
                        break;
                    }
                    default:
                        throw new InvalidOperationException("Unsupported UWR request kind.");
                }

                return request;
            }
            catch
            {
                DisposeRequest(request, _info);
                throw;
            }
        }

        public void ProcessResponse(UnityWebRequest uwr)
        {
            switch (_requestKind)
            {
                case RequestKind.Texture:
                    LoadTextureResponse(uwr, _info);
                    break;
                case RequestKind.Text:
                case RequestKind.Post:
                case RequestKind.Upload:
                    LoadTextResponse(uwr, _info);
                    break;
                case RequestKind.Binary:
                    LoadBinaryResponse(uwr, _info);
                    break;
                case RequestKind.AssetBundle:
                    LoadAssetBundleResponse(uwr, _info);
                    break;
                default:
                    throw new InvalidOperationException("Unsupported UWR response kind.");
            }
        }

        public bool CanRetry => _requestKind == RequestKind.Texture ||
                                _requestKind == RequestKind.Text ||
                                _requestKind == RequestKind.Binary ||
                                _requestKind == RequestKind.AssetBundle;
    }

    private static RequestCommand<T> CreateCommand<T>(Action<int, T> completeCallback)
    {
        var command = DataFactory.Get<RequestCommand<T>>();
        command.Configure(completeCallback);
        return command;
    }

    private static IEnumerator LoadUWR(RequestOperation operation)
    {
        try
        {
            for (var retryIndex = 0; retryIndex <= MaxRetries; retryIndex++)
            {
                if (operation.Info.IsFinished)
                {
                    yield break;
                }

                UnityWebRequest uwr = null;
                Exception factoryException = null;
                // Iterator methods cannot yield inside a try block with a catch clause.
                try
                {
                    uwr = operation.CreateRequest();
                    if (uwr == null)
                    {
                        throw new InvalidOperationException("The request factory returned null.");
                    }

                    uwr.timeout = RequestTimeoutSeconds;
                }
                catch (Exception exception)
                {
                    factoryException = exception;
                }

                if (factoryException != null)
                {
                    DisposeRequest(uwr, operation.Info);
                    CompleteFailure(operation.Info, uwr, RuntimeFailureState, GetExceptionMessage(factoryException, "The request could not be created."));
                    yield break;
                }

                operation.ShouldRetry = false;
                yield return SendAndProcess(operation, uwr, retryIndex);

                if (operation.Info.IsFinished)
                {
                    yield break;
                }

                if (operation.ShouldRetry)
                {
                    for (var waitStep = 0; waitStep <= retryIndex; waitStep++)
                    {
                        yield return operation.GetRetryWait();
                    }
                }
            }
        }
        finally
        {
            DataFactory.Release(operation);
        }
    }

    private static IEnumerator SendAndProcess(RequestOperation operation, UnityWebRequest uwr, int retryIndex)
    {
        AsyncOperation sendOperation = null;
        Exception sendException = null;
        try
        {
            sendOperation = uwr.SendWebRequest();
        }
        catch (Exception exception)
        {
            sendException = exception;
        }

        if (sendException != null || sendOperation == null)
        {
            DisposeRequest(uwr, operation.Info);
            CompleteFailure(operation.Info, uwr, RuntimeFailureState, GetExceptionMessage(sendException, "The request could not be started."));
            yield break;
        }

        try
        {
            yield return sendOperation;

            try
            {
                if (uwr.result == UnityWebRequest.Result.Success)
                {
                    operation.ProcessResponse(uwr);
                    if (!operation.Info.IsFinished)
                    {
                        CompleteFailure(operation.Info, uwr, RuntimeFailureState, "The response loader did not complete the request.");
                    }
                }
                else if (retryIndex < MaxRetries && operation.CanRetry && IsRetryable(uwr))
                {
                    operation.ShouldRetry = true;
                }
                else if (uwr.result == UnityWebRequest.Result.DataProcessingError)
                {
                    CompleteFailure(operation.Info, uwr, PayloadFailureState, GetProcessingError(uwr));
                }
                else
                {
                    CompleteFailure(operation.Info, uwr, RequestFailureState, GetRequestError(uwr));
                }
            }
            catch (Exception exception)
            {
                if (!operation.Info.IsFinished)
                {
                    CompleteFailure(operation.Info, uwr, RuntimeFailureState, GetExceptionMessage(exception, "The response could not be processed."));
                }
            }
        }
        finally
        {
            DisposeRequest(uwr, operation.Info);
        }
    }

    private static void DisposeRequest(UnityWebRequest uwr, HttpRequestInfo info)
    {
        if (uwr == null)
        {
            return;
        }

        try
        {
            uwr.Dispose();
        }
        catch (Exception exception)
        {
            if (!info.IsFinished)
            {
                CompleteFailure(info, uwr, RuntimeFailureState, GetExceptionMessage(exception, "The request could not be disposed."));
            }
            else
            {
                Debug.LogException(exception);
            }
        }
    }

    private static void CompleteFailure(HttpRequestInfo info, UnityWebRequest uwr, int state, string error)
    {
        info.Fail(state, GetResponseCode(uwr), error);
    }

    private static string GetExceptionMessage(Exception exception, string fallback)
    {
        return exception == null || string.IsNullOrEmpty(exception.Message) ? fallback : exception.Message;
    }

    private static T GetHandler<T>(UnityWebRequest uwr, HttpRequestInfo info, string error) where T : DownloadHandler
    {
        var handler = uwr == null ? null : uwr.downloadHandler as T;
        if (handler == null)
        {
            CompleteFailure(info, uwr, RuntimeFailureState, error);
        }

        return handler;
    }

    private static void CompletePayload(HttpRequestInfo info, UnityWebRequest uwr, object payload, string error)
    {
        var missing = payload == null;
        if (!missing && payload is UnityEngine.Object unityObject)
        {
            missing = unityObject == null;
        }

        if (!missing)
        {
            info.Suc(payload, GetResponseCode(uwr));
            return;
        }

        CompleteFailure(info, uwr, PayloadFailureState, error);
    }

    private static bool IsRetryable(UnityWebRequest uwr)
    {
        if (uwr.result == UnityWebRequest.Result.ConnectionError)
        {
            return true;
        }

        var responseCode = GetResponseCode(uwr);
        return responseCode == 408 || responseCode == 429 || (responseCode >= 500 && responseCode <= 599);
    }

    private static string GetRequestError(UnityWebRequest uwr)
    {
        if (!string.IsNullOrEmpty(uwr.error))
        {
            return uwr.error;
        }

        var responseCode = GetResponseCode(uwr);
        return responseCode > 0 ? $"HTTP request failed with status {responseCode}." : "The request failed.";
    }

    private static string GetProcessingError(UnityWebRequest uwr)
    {
        return string.IsNullOrEmpty(uwr.error) ? "The response could not be processed." : uwr.error;
    }
}
