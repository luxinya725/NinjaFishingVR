using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RadarSystem : MonoBehaviour
{
    private Transform sweepTransform;
    private Transform boat;

    [SerializeField] private GameObject radarDotPrefab;
    [SerializeField] private float radarSweepAngleOffset = 0f;
    [SerializeField] private Vector3 dotScale = Vector3.one;

    [SerializeField] private float rotationSpeed = 60f;
    [SerializeField] private float radarScale = 0.15f;
    [SerializeField] private float radarRange = 50f;

    [SerializeField] private float radarRadius = 120f;
    [SerializeField] private float holdTime = 1f;
    [SerializeField] private float fadeTime = 0.5f;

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
            float fishAngle = Mathf.Atan2(localPos.x, localPos.z) * Mathf.Rad2Deg + radarSweepAngleOffset;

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

                dot.transform.localScale = dotScale;

                
                // Map world distance to radar UI distance proportionally
                float distanceWorld = new Vector2(localPos.x, localPos.z).magnitude;
                float distanceUI = (distanceWorld / radarRange) * radarRadius;

                // Clamp to radar circle edge
                distanceUI = Mathf.Min(distanceUI, radarRadius);

                // Get direction and apply UI distance
                Vector2 direction = new Vector2(localPos.x, localPos.z).normalized;
                Vector2 radarPos = direction * distanceUI;

                dot.transform.localPosition = (Vector3)radarPos;



                // clamp inside radar circle
                if (radarPos.magnitude > radarRadius)
                {
                    radarPos = radarPos.normalized * radarRadius;
                }

                dot.transform.localPosition = (Vector3)radarPos;

                StartCoroutine(BlipLifetime(dot, holdTime, fadeTime));
            }
        }
    }

    private IEnumerator BlipLifetime(GameObject dot, float holdTime, float fadeTime)
    {
        yield return new WaitForSeconds(holdTime);

        if (dot == null) yield break;

        var sr = dot.GetComponent<SpriteRenderer>();

        if (sr != null)
        {
            sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f);

            float t = 0f;

            while (t < fadeTime)
            {
                t += Time.deltaTime;
                float alpha = Mathf.Lerp(1f, 0f, t / fadeTime);
                Color col = new(sr.color.r, sr.color.g, sr.color.b, alpha);
                sr.color = col;
                yield return null;
            }

            Destroy(dot);
            yield break;
        }

        Destroy(dot);
    }
}