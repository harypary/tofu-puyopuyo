using UnityEngine;

/// <summary>シーンは空のまま、起動時に全部組み立てる。</summary>
public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (GameManager.Instance != null) return;
        _ = Store.Japan; _ = Lang.Japanese; // 地域は、下で文化を固定する前に読む
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Application.runInBackground = true; // 別の窓をさわっても止めない（iPhone には影響なし）
        AutoTest.ReadArgs();

        var cam = Camera.main;
        if (cam == null) { var c = new GameObject("Main Camera") { tag = "MainCamera" }; cam = c.AddComponent<Camera>(); c.AddComponent<AudioListener>(); }
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.2f, .6f, .9f);
        cam.fieldOfView = 60; cam.nearClipPlane = 1; cam.farClipPlane = 180;
        // 色はシェーダーで決めているので、後がけの効果は切る
        foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None)) v.enabled = false;
        var cd = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); if (cd != null) cd.renderPostProcessing = false;

        new GameObject("Sound").AddComponent<SoundKit>();
        new GameObject("Stamina").AddComponent<StaminaManager>();
        new GameObject("Ads").AddComponent<AdManager>();
        new GameObject("Store").AddComponent<Store>();
        new GameObject("Effect").AddComponent<GameEffect>();
        new GameObject("Backdrop").AddComponent<Backdrop>();
        var sp = new GameObject("Spawner").AddComponent<Spawner>();
        var gm = new GameObject("GameManager").AddComponent<GameManager>(); gm.spawner = sp;
        new GameObject("Versus").AddComponent<Versus>();
        new GameObject("UI").AddComponent<UIManager>();
        AutoTest.Attach();
    }
}
