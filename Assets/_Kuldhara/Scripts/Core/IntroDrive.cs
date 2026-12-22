using System.Collections;
using UnityEngine;

// Opening drive (FPP): the existing Prologue jeep follows a waypoint path in from the east and dies at its own Prologue pose.
// The one MainCamera (and the FPS arms) ride in the driver's seat, then go back to PlayerMain under a black frame: no second camera, no teleport.
public class IntroDrive : MonoBehaviour
{
    [SerializeField] private Transform jeep, seatEye, arms, flashlightModel, path, glimpse;
    [SerializeField] private Transform[] rideAlong; // props sitting in the cab (phone, camera bag) travel with the jeep
    [SerializeField] private Light headlight; // on with the ignition, stutters and dies with the engine
    [SerializeField] private AudioSource engine, wind, phone, sfx;
    [SerializeField] private AudioClip ignition, phoneBuzz, swell, metal, engineFail, doorOpen;
    [SerializeField] private AudioClip[] steps;
    [SerializeField] private Vector3 armsOnWheel = new Vector3(0f, -0.3f, 0.1f); // FPSArms offset under SeatEye so the hands sit on the wheel
    [SerializeField] private Vector2 phoneLook = new Vector2(42f, 78f), mirrorLook = new Vector2(-8f, 35f); // pitch, yaw; left-hand drive: phone and mirror are to the right
    [SerializeField] private float driveStart = 7f, driveEnd = 75f;

    private const int Samples = 512;
    private const float Step = 0.02f;
    private bool skipped;
    private Vector3[] pts;
    private float[] len, cum;

    // Ends the drive at the next frame; Play() still runs its full hand-back, so nothing is left in the jeep.
    public void Skip() => skipped = true;

    public IEnumerator Play(CanvasGroup fade, string[] lines)
    {
        var camT = Camera.main.transform;
        var cam = camT.GetComponent<Camera>();
        Transform camParent = camT.parent, armsParent = arms ? arms.parent : null;
        Vector3 camPos = camT.localPosition, armsPos = arms ? arms.localPosition : Vector3.zero;
        Quaternion armsRot = arms ? arms.localRotation : Quaternion.identity;
        float near = cam.nearClipPlane, far = cam.farClipPlane;
        Vector3 endPos = jeep.position;
        Quaternion endRot = jeep.rotation;
        var torch = TorchController.Instance;
        bool torchWasOn = torch && torch.IsOn;

        var props = new Transform[rideAlong.Length];
        for (int i = 0; i < rideAlong.Length; i++) { props[i] = rideAlong[i].parent; rideAlong[i].SetParent(jeep, true); }
        BuildPath(endPos);
        BuildSpeedTable();

        camT.SetParent(seatEye, false);
        camT.localPosition = Vector3.zero;
        if (arms) { arms.SetParent(seatEye, false); arms.localPosition = armsPos + armsOnWheel; } // arms stay on the wheel while the head turns
        if (torch) torch.SetOn(false);
        if (flashlightModel) flashlightModel.gameObject.SetActive(false);
        cam.nearClipPlane = 0.05f;           // cab interior is inside the default near plane
        cam.farClipPlane = Mathf.Min(far, 180f); // the drive sees outside the baked occlusion area
        if (glimpse) glimpse.gameObject.SetActive(false);

        Vector2 look = Vector2.zero;
        Quaternion rot = PoseAt(0f, endRot, out Vector3 pos);
        float prev = -1f;
        for (float t = 0f; t < driveEnd && !skipped; prev = t, t += Time.deltaTime)
        {
            bool At(float a) => prev < a && t >= a;
            if (At(1.5f)) One(sfx, ignition);
            if (At(2.5f)) { engine.Play(); wind.Play(); if (headlight) headlight.enabled = true; }
            if (t < 7f) fade.alpha = 1f - Mathf.InverseLerp(4f, 6.5f, t);
            if (At(9f)) Say(lines, 0);
            if (At(14f)) Say(lines, 1);
            if (At(20f) && phoneBuzz) { phone.clip = phoneBuzz; phone.volume = 1f; phone.Play(); }
            if (At(22f)) phone.Stop(); // two buzzes, then the phone goes quiet
            if (At(44f)) One(sfx, swell, 0.6f);
            if (At(55f) && glimpse) { glimpse.gameObject.SetActive(true); if (metal && HorrorAudio.Instance) HorrorAudio.Instance.Play3D(metal, glimpse.position, 0.7f, 200f); }
            if (At(55.6f) && glimpse) glimpse.gameObject.SetActive(false);
            if (At(63f)) One(sfx, engineFail);
            if (At(66f)) Say(lines, lines.Length - 1); // canon: no recording in the drive, the phone only buzzes

            float speed = Speed(t);
            if (headlight && t > 63f) headlight.enabled = Mathf.PerlinNoise(t * 9f, 3f) < Mathf.Lerp(0.8f, 0.1f, (t - 63f) / 9f);
            engine.pitch = 0.75f + 0.55f * speed;
            if (t > 63f) engine.volume = Mathf.Lerp(engine.volume, speed, Time.deltaTime * 4f);

            rot = Quaternion.Slerp(rot, PoseAt(Distance(t), endRot, out pos), 1f - Mathf.Exp(-6f * Time.deltaTime));
            jeep.SetPositionAndRotation(pos, rot);

            Vector2 target = t > 22f && t < 29f ? phoneLook : t > 40f && t < 42.5f ? mirrorLook : Vector2.zero;
            look = Vector2.Lerp(look, target, 1f - Mathf.Exp(-2.5f * Time.deltaTime));
            float s = 0.15f + speed, n = t * 9f;
            camT.localRotation = Quaternion.Euler(look.x + (Mathf.PerlinNoise(n, 0f) - 0.5f) * 0.7f * s,
                                                  look.y + (Mathf.PerlinNoise(0f, n) - 0.5f) * 0.5f * s,
                                                  (Mathf.PerlinNoise(n, n) - 0.5f) * 0.6f * s);
            yield return null;
        }

        if (!skipped)
        {
            jeep.SetPositionAndRotation(endPos, endRot); // exact Prologue pose
            engine.Stop();
            for (float t = 0f; t < 1.2f && !skipped; t += Time.deltaTime) yield return null;
        }
        for (float a = fade.alpha; a < 1f; a += Time.deltaTime / 0.6f) { fade.alpha = a; yield return null; }
        fade.alpha = 1f;
        jeep.SetPositionAndRotation(endPos, endRot); // skipped mid-drive: jump there under black
        if (glimpse) glimpse.gameObject.SetActive(false);
        if (skipped) { engine.Stop(); phone.Stop(); sfx.Stop(); }
        else One(sfx, doorOpen);

        if (headlight) headlight.enabled = false;

        // Hand back under black: camera and arms return to PlayerMain, which never moved.
        camT.SetParent(camParent, false);
        camT.localPosition = camPos;
        camT.localRotation = Quaternion.identity;
        if (arms) { arms.SetParent(armsParent, false); arms.localPosition = armsPos; arms.localRotation = armsRot; }
        if (flashlightModel) flashlightModel.gameObject.SetActive(true);
        if (torch && torchWasOn) torch.SetOn(true);
        cam.nearClipPlane = near;
        cam.farClipPlane = far;
        for (int i = 0; i < rideAlong.Length; i++) rideAlong[i].SetParent(props[i], true);

        if (!skipped) yield return new WaitForSeconds(0.9f);
        for (int i = 0; !skipped && i < 3 && steps.Length > 0; i++) { One(sfx, steps[i % steps.Length], 0.8f); yield return new WaitForSeconds(0.45f); }
        wind.Stop();
        gameObject.SetActive(false);
    }

    private static void One(AudioSource s, AudioClip c, float volume = 1f) { if (s && c) s.PlayOneShot(c, volume); } // clips may be unassigned until final audio lands

    private static void Say(string[] lines, int i)
    {
        if (i < lines.Length && GameManager.Instance) GameManager.Instance.Toast(lines[i], 3.2f);
    }

    // 0..1 throttle: pull away, cruise, slow where the road narrows, then the engine sputters out.
    private float Speed(float t)
    {
        if (t < driveStart) return 0f;
        if (t < 63f) return Mathf.SmoothStep(0f, 1f, (t - driveStart) / 5f) * Mathf.Lerp(1f, 0.75f, Mathf.InverseLerp(45f, 50f, t));
        return 0.75f * (1f - Mathf.SmoothStep(0f, 1f, (t - 63f) / (driveEnd - 63f))) * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(t * 7f)));
    }

    private void BuildSpeedTable()
    {
        cum = new float[Mathf.CeilToInt(driveEnd / Step) + 2];
        for (int i = 1; i < cum.Length; i++) cum[i] = cum[i - 1] + Speed(i * Step) * Step;
    }

    // Distance along the path, scaled so the speed profile ends exactly on the last point.
    private float Distance(float t)
    {
        float f = Mathf.Clamp(t / Step, 0f, cum.Length - 1.001f);
        int i = (int)f;
        float d = Mathf.Lerp(cum[i], cum[i + 1], f - i) / cum[cum.Length - 1];
        return d * len[Samples - 1];
    }

    private void BuildPath(Vector3 end)
    {
        int n = path.childCount;
        var w = new Vector3[n + 1];
        for (int i = 0; i < n; i++) w[i] = path.GetChild(i).position;
        w[n] = end;
        pts = new Vector3[Samples];
        len = new float[Samples];
        for (int i = 0; i < Samples; i++)
        {
            float f = i / (Samples - 1f) * n;
            int k = Mathf.Min((int)f, n - 1);
            float u = f - k;
            Vector3 p0 = w[Mathf.Max(k - 1, 0)], p1 = w[k], p2 = w[k + 1], p3 = w[Mathf.Min(k + 2, n)];
            Vector3 p = 0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u * u + (3f * p1 - p0 - 3f * p2 + p3) * u * u * u);
            var ter = Terrain.activeTerrain;
            if (ter) p.y = ter.SampleHeight(p) + ter.transform.position.y;
            pts[i] = p;
            len[i] = i == 0 ? 0f : len[i - 1] + Vector3.Distance(pts[i - 1], p);
        }
        Debug.Assert(Vector3.Distance(new Vector3(pts[Samples - 1].x, 0f, pts[Samples - 1].z), new Vector3(end.x, 0f, end.z)) < 0.01f, "IntroDrive path must end on the jeep's Prologue pose");
    }

    private Quaternion PoseAt(float d, Quaternion endRot, out Vector3 pos)
    {
        int i = System.Array.BinarySearch(len, d);
        if (i < 0) i = ~i;
        i = Mathf.Clamp(i, 1, Samples - 1);
        pos = Vector3.Lerp(pts[i - 1], pts[i], Mathf.InverseLerp(len[i - 1], len[i], d));
        var dir = pts[Mathf.Min(i + 2, Samples - 1)] - pts[Mathf.Max(i - 2, 0)];
        var rot = dir.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(dir) : endRot;
        return Quaternion.Slerp(rot, endRot, Mathf.InverseLerp(4f, 0f, len[Samples - 1] - d)); // settle into the exact parked heading
    }
}
