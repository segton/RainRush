using TMPro;
using UnityEngine;
using Unity.UI.Shaders.Sample;

public class ArcadeCarHUD : MonoBehaviour
{
    [Header("Target")]
    public ArcadeCarControllerBase car;

    [Header("Speed")]
    public TMP_Text speedText;

    [Header("Bars")]
    public CustomSlider greenBarSlider;
    public CustomSlider driftChargeSlider;

    [Header("Optional Third Bar")]
    public CustomSlider turboBarSlider;

    [Header("Labels")]
    public TMP_Text driftStageText;
    public TMP_Text boostModeText;

    [Header("Max Values")]
    public float maxGreenEnergy = 100f;
    public float maxDriftCharge = 100f;
    public float maxTurboMeter = 100f;

    [Header("Smoothing")]
    public bool smoothBars = true;
    public float barLerpSpeed = 12f;

    private float displayedGreen;
    private float displayedDrift;
    private float displayedTurbo;

    private void Start()
    {
        if (car == null)
            return;

        displayedGreen = car.CurrentGreenEnergy;
        displayedDrift = car.CurrentDriftCharge;
        displayedTurbo = car.CurrentTurboMeter;

        ApplySliderInstant(greenBarSlider, displayedGreen, maxGreenEnergy);
        ApplySliderInstant(driftChargeSlider, displayedDrift, maxDriftCharge);
        ApplySliderInstant(turboBarSlider, displayedTurbo, maxTurboMeter);
    }

    private void Update()
    {
        if (car == null)
            return;

        if (speedText != null)
            speedText.text = Mathf.RoundToInt(car.CurrentSpeedKmh) + " KM/H";

        float targetGreen = car.CurrentGreenEnergy;
        float targetDrift = car.CurrentDriftCharge;
        float targetTurbo = car.CurrentTurboMeter;

        if (smoothBars)
        {
            displayedGreen = Mathf.Lerp(displayedGreen, targetGreen, Time.deltaTime * barLerpSpeed);
            displayedDrift = Mathf.Lerp(displayedDrift, targetDrift, Time.deltaTime * barLerpSpeed);
            displayedTurbo = Mathf.Lerp(displayedTurbo, targetTurbo, Time.deltaTime * barLerpSpeed);
        }
        else
        {
            displayedGreen = targetGreen;
            displayedDrift = targetDrift;
            displayedTurbo = targetTurbo;
        }

        ApplySlider(greenBarSlider, displayedGreen, maxGreenEnergy);
        ApplySlider(driftChargeSlider, displayedDrift, maxDriftCharge);
        ApplySlider(turboBarSlider, displayedTurbo, maxTurboMeter);

        if (driftStageText != null)
        {
            if (car.CurrentDriftChargeStage >= 2)
                driftStageText.text = "x2";
            else if (car.CurrentDriftChargeStage >= 1)
                driftStageText.text = "x1";
            else if (car.IsDrifting)
                driftStageText.text = "xD";
            else
                driftStageText.text = "";
        }

        if (boostModeText != null)
        {
            if (car.IsBoosting)
                boostModeText.text = "BOOST";
            else
                boostModeText.text = "";
        }
    }

    private void ApplySlider(CustomSlider slider, float currentValue, float maxValue)
    {
        if (slider == null)
            return;

        float normalized = NormalizeBarValue(currentValue, maxValue);
        slider.Value = normalized;
    }

    private void ApplySliderInstant(CustomSlider slider, float currentValue, float maxValue)
    {
        if (slider == null)
            return;

        float normalized = NormalizeBarValue(currentValue, maxValue);
        slider.SetValueWithoutNotify(normalized);
    }

    private float NormalizeBarValue(float currentValue, float maxValue)
    {
        float safeMax = Mathf.Max(1f, maxValue);
        return Mathf.Clamp01(currentValue / safeMax);
    }
}