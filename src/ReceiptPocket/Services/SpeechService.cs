#if ANDROID
using Android.Content;
using Android.OS;
using Android.Speech;
#endif

namespace ReceiptPocket.Services;

public sealed class SpeechSession
{
    public event Action<string>? PartialText;
    public event Action<float>? Level;
    public event Action<string>? Finished;
    public event Action<string>? Failed;

#if ANDROID
    private SpeechRecognizer? recognizer;
    private string lastText = "";
    private bool done;
#endif

    public static bool IsAvailable
    {
        get
        {
#if ANDROID
            return Platform.CurrentActivity is { } activity && SpeechRecognizer.IsRecognitionAvailable(activity);
#else
            return false;
#endif
        }
    }

    public void Start()
    {
#if ANDROID
        var activity = Platform.CurrentActivity ?? throw new InvalidOperationException("Ses tanıma başlatılamadı.");
        recognizer = SpeechRecognizer.CreateSpeechRecognizer(activity) ?? throw new InvalidOperationException("Ses tanıma başlatılamadı.");
        recognizer.SetRecognitionListener(new Listener(this));
        var intent = new Intent(RecognizerIntent.ActionRecognizeSpeech);
        intent.PutExtra(RecognizerIntent.ExtraLanguageModel, RecognizerIntent.LanguageModelFreeForm);
        intent.PutExtra(RecognizerIntent.ExtraLanguage, "tr-TR");
        intent.PutExtra(RecognizerIntent.ExtraPartialResults, true);
        intent.PutExtra(RecognizerIntent.ExtraSpeechInputCompleteSilenceLengthMillis, 2500L);
        recognizer.StartListening(intent);
#endif
    }

    public void Stop()
    {
#if ANDROID
        recognizer?.StopListening();
#endif
    }

    public void Cancel()
    {
#if ANDROID
        done = true;
        recognizer?.Cancel();
        Release();
#endif
    }

#if ANDROID
    private void Release()
    {
        recognizer?.Destroy();
        recognizer = null;
    }

    private void OnPartial(string text)
    {
        if (done || string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        lastText = text;
        PartialText?.Invoke(text);
    }

    private void OnFinal(string text)
    {
        if (done)
        {
            return;
        }

        done = true;
        Release();
        Finished?.Invoke(string.IsNullOrWhiteSpace(text) ? lastText : text);
    }

    private void OnError(SpeechRecognizerError error)
    {
        if (done)
        {
            return;
        }

        done = true;
        Release();
        if (lastText.Length > 0)
        {
            Finished?.Invoke(lastText);
            return;
        }

        Failed?.Invoke(error switch
        {
            SpeechRecognizerError.NoMatch or SpeechRecognizerError.SpeechTimeout => "Ses anlaşılamadı. Tekrar dene ya da yaz.",
            SpeechRecognizerError.InsufficientPermissions => "Mikrofon izni verilmedi.",
            SpeechRecognizerError.Network or SpeechRecognizerError.NetworkTimeout => "Ses tanıma için internet bağlantısı gerekiyor.",
            _ => "Ses tanıma çalışmadı. Yazarak devam edebilirsin."
        });
    }

    private static string First(Bundle? bundle) =>
        bundle?.GetStringArrayList(SpeechRecognizer.ResultsRecognition)?.FirstOrDefault() ?? "";

    private sealed class Listener(SpeechSession owner) : Java.Lang.Object, IRecognitionListener
    {
        public void OnBeginningOfSpeech()
        {
        }

        public void OnBufferReceived(byte[]? buffer)
        {
        }

        public void OnEndOfSpeech()
        {
        }

        public void OnError(SpeechRecognizerError error) => owner.OnError(error);

        public void OnEvent(int eventType, Bundle? @params)
        {
        }

        public void OnPartialResults(Bundle? partialResults) => owner.OnPartial(First(partialResults));

        public void OnReadyForSpeech(Bundle? @params)
        {
        }

        public void OnResults(Bundle? results) => owner.OnFinal(First(results));

        public void OnRmsChanged(float rmsdB) => owner.Level?.Invoke(rmsdB);
    }
#endif
}
