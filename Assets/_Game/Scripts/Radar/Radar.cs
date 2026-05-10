using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RadarSystem : MonoBehaviour
{
    private Transform sweepTransform;
    private Transform boat;

    [SerializeField] private GameObject radarDotPrefab;

    private float rotationSpeed = 60f;
    private float radarScale = 0.15f;
    private float radarRange = 50f;

    [SerializeField] private float radarRadius = 120f;

    private float lastSweepAngle;

    private HashSet<FishCompetitor> detectedFish = new HashSet<FishCompetitor>();

    private Transform radarDots;

    private HashSet<FishCompetitor> hitThisSweep = new HashSet<FishCompetitor>();

    private void Awake()
    {
        GameObject radarLineObj = GameObject.Find("RadarLine");
        if (radarLineObj == null)
        {
            Debug.LogError("RadarLine NOT found!");
            return;
        }
        sweepTransform = radarLineObj.transform;

        GameObject boatObj = GameObject.FindWithTag("Boat");
        if (boatObj == null)
        {
            Debug.LogError("Boat NOT found!");
            return;
        }
        boat = boatObj.transform;

        GameObject dotsObj = GameObject.Find("RadarDots");
        if (dotsObj == null)
        {
            Debug.LogError("RadarDots NOT found!");
            return;
        }
        radarDots = dotsObj.transform;
    }

    private void Update()
    {
        sweepTransform.eulerAngles += new Vector3(0, 0, rotationSpeed * Time.deltaTime);

        //  detect new full rotation
        float currentAngle = sweepTransform.eulerAngles.z;

        if (currentAngle < lastSweepAngle)
        {
            hitThisSweep.Clear();
        }

        lastSweepAngle = currentAngle;


        UpdateRadar();
    }

    private void UpdateRadar()
    {
        if (boat == null || sweepTransform == null) return;

        FishCompetitor[] fishList =
            Object.FindObjectsByType<FishCompetitor>(FindObjectsSortMode.None);

        foreach (FishCompetitor fish in fishList)
        {
            Vector3 offset = fish.transform.position - boat.position;
            offset.y = 0;

            // range check
            if (offset.sqrMagnitude > radarRange * radarRange)
            {
                detectedFish.Remove(fish);
                continue;
            }

            // fish position relative to boat
            Vector3 localPos = boat.InverseTransformPoint(fish.transform.position);

            localPos.y = 0f;

            // fish angle around boat
            float fishAngle = Mathf.Atan2(localPos.x, localPos.z) * Mathf.Rad2Deg;

            // convert angle to 0-360
            fishAngle = (fishAngle + 360f) % 360f;

            // radar sweep angle
            float sweepAngle = -sweepTransform.localEulerAngles.z;
            // compare fish angle vs sweep angle
            float sweepStep = rotationSpeed * Time.deltaTime;
            float diff = Mathf.DeltaAngle(sweepAngle - sweepStep, fishAngle);


            // radar detects fish
            if (Mathf.Abs(diff) < (10f + sweepStep) && !hitThisSweep.Contains(fish))
            {
                hitThisSweep.Add(fish);

                GameObject dot = Instantiate(radarDotPrefab);

                dot.transform.SetParent(radarDots, false);

                dot.transform.SetAsLastSibling();

                dot.transform.localScale = Vector3.one * 0.1f;

                // radar UI position
                Vector2 radarPos = new Vector2(localPos.x, localPos.z) * radarScale;

                // clamp inside radar circle
                if (radarPos.magnitude > radarRadius)
                {
                    radarPos = radarPos.normalized * radarRadius;
                }

                dot.transform.localPosition = new Vector3(radarPos.x, radarPos.y, 0f);

                var img = dot.GetComponent<UnityEngine.UI.Image>();

                if (img != null)
                    img.color = Color.red;

                StartCoroutine(BlipLifetime(dot, 1f, 0.5f));
            }
        }
    }

    private IEnumerator BlipLifetime(GameObject obj, float holdTime, float fadeTime)
    {
        yield return new WaitForSeconds(holdTime);

        if (obj == null) yield break;

        CanvasGroup cg = obj.GetComponent<CanvasGroup>();

        if (cg != null)
        {
            float t = 0f;

            while (t < fadeTime)
            {
                t += Time.deltaTime;
                cg.alpha = Mathf.Lerp(1f, 0f, t / fadeTime);
                yield return null;
            }

            Destroy(obj);
            yield break;
        }

        // fallback: Image fade
        UnityEngine.UI.Image img = obj.GetComponent<UnityEngine.UI.Image>();

        if (img != null)
        {
            Color start = img.color;
            float t = 0f;

            while (t < fadeTime)
            {
                t += Time.deltaTime;
                img.color = new Color(start.r, start.g, start.b, Mathf.Lerp(1f, 0f, t / fadeTime));
                yield return null;
            }
        }

        Destroy(obj);
    }
}