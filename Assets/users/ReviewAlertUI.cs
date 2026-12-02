using UnityEngine;
using Google.Play.Review;

public class ReviewAlertUI : MonoBehaviour
{
    [SerializeField] TMPro.TMP_Text title;
    [SerializeField] TMPro.TMP_Text text;
    [SerializeField] GameObject panel;

    private void Start()
    {
        Close();
        Events.ReviewAlert += ReviewAlert;
    }
    private void OnDestroy()
    {
        Events.ReviewAlert -= ReviewAlert;
    }

    private void ReviewAlert()
    {
        print("has key:  " + PlayerPrefs.HasKey("review"));
        if (!PlayerPrefs.HasKey("review"))
            SetOn();
    }

    public void SetOn()
    {
        title.text = "That was awesome!";
        text.text = "We’d love your feedback — please rate us on Google Play!";
        panel.SetActive(true);
    }
    public void Rate()
    {
        RequestReview();
    }
    public void RateManually()
    {
        Application.OpenURL("https://play.google.com/store/apps/details?id=" + Application.identifier);
        Close();
    }
    public void Close()
    {
        panel.SetActive(false);
    }
    private ReviewManager _reviewManager;
    private PlayReviewInfo _playReviewInfo;

    void RequestReview()
    {
        print("LaunchReviewFlow");

        _reviewManager = new ReviewManager();
        var requestFlowOperation = _reviewManager.RequestReviewFlow();

        requestFlowOperation.Completed += (operation) =>
        {
            if (operation.Error != ReviewErrorCode.NoError)
            {
                Debug.LogError("RequestReviewFlow failed: " + operation.Error);
                return;
            }
            print("LaunchReviewFlow 2");

            _playReviewInfo = operation.GetResult();

            // 2. Lanzar el diálogo de reseña
            var launchFlowOperation = _reviewManager.LaunchReviewFlow(_playReviewInfo);
            launchFlowOperation.Completed += (launchOperation) =>
            {
                if (launchOperation.Error != ReviewErrorCode.NoError)
                {
                    Debug.LogError("LaunchReviewFlow failed: " + launchOperation.Error);
                }
                else
                {
                    Debug.Log("Review flow completed successfully!");
                    PlayerPrefs.SetString("review", "done");
                }

                _playReviewInfo = null;
            };
        };
    }

}
