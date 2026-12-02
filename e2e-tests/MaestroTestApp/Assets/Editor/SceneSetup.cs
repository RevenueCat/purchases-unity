using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

static class SceneSetup
{
    [MenuItem("Build/Setup Scene")]
    public static void SetupScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camera = new GameObject("Main Camera");
        camera.AddComponent<Camera>();
        camera.tag = "MainCamera";

        var eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
        eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

        var canvas = new GameObject("Canvas");
        var canvasComp = canvas.AddComponent<Canvas>();
        canvasComp.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(375, 812);
        canvas.AddComponent<GraphicRaycaster>();

        var testCasesScreen = CreatePanel(canvas.transform, "TestCasesScreen");
        CreateText(testCasesScreen.transform, "Title", "Test Cases", 24, FontStyle.Bold,
            new Vector2(0, 0.7f), new Vector2(1, 1f), TextAnchor.MiddleCenter);

        CreateButton(testCasesScreen.transform, "CustomCheckpointPresenterButton", "Custom checkpoint presenter",
            new Vector2(0.1f, 0.6f), new Vector2(0.9f, 0.68f));

        CreateButton(testCasesScreen.transform, "CheckpointCustomErrorDialogButton", "Checkpoint custom error dialog",
            new Vector2(0.1f, 0.5f), new Vector2(0.9f, 0.58f));

        CreateButton(testCasesScreen.transform, "PurchaseButton", "Purchase through paywall",
            new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.4f));

        CreateButton(testCasesScreen.transform, "CheckpointButton", "Checkpoint",
            new Vector2(0.1f, 0.2f), new Vector2(0.9f, 0.28f));

        CreateButton(testCasesScreen.transform, "CheckpointUnknownButton", "Checkpoint unknown identifier",
            new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.18f));

        var purchaseScreen = CreatePanel(canvas.transform, "PurchaseScreen");
        purchaseScreen.SetActive(false);

        var entitlementsLabel = CreateText(purchaseScreen.transform, "EntitlementsLabel", "Entitlements: none", 16, FontStyle.Normal,
            new Vector2(0, 0.6f), new Vector2(1, 0.7f), TextAnchor.MiddleCenter);

        var paywallResultLabel = CreateText(purchaseScreen.transform, "PaywallResultLabel", "Paywall result: not completed", 14, FontStyle.Normal,
            new Vector2(0, 0.3f), new Vector2(1, 0.4f), TextAnchor.MiddleCenter);

        CreateButton(purchaseScreen.transform, "PaywallButton", "Present Paywall",
            new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0.5f));

        var errorLabel = CreateText(purchaseScreen.transform, "ErrorLabel", "", 14, FontStyle.Normal,
            new Vector2(0, 0.2f), new Vector2(1, 0.3f), TextAnchor.MiddleCenter);
        errorLabel.color = Color.red;
        errorLabel.gameObject.SetActive(false);

        CreateButton(purchaseScreen.transform, "BackButton", "Back",
            new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.2f));

        var checkpointScreen = CreatePanel(canvas.transform, "CheckpointScreen");
        checkpointScreen.SetActive(false);

        var checkpointIdentifierLabel = CreateText(checkpointScreen.transform, "CheckpointIdentifierLabel", "Identifier: ", 16, FontStyle.Normal,
            new Vector2(0, 0.8f), new Vector2(1, 0.9f), TextAnchor.MiddleCenter);

        CreateButton(checkpointScreen.transform, "HitCheckpointButton", "Hit checkpoint",
            new Vector2(0.1f, 0.65f), new Vector2(0.9f, 0.75f));

        var checkpointStatusLabel = CreateText(checkpointScreen.transform, "CheckpointStatusLabel", "Callback: not invoked", 14, FontStyle.Normal,
            new Vector2(0, 0.58f), new Vector2(1, 0.64f), TextAnchor.MiddleCenter);

        var checkpointLineLabels = new Text[4];
        for (var i = 0; i < checkpointLineLabels.Length; i++)
        {
            checkpointLineLabels[i] = CreateText(checkpointScreen.transform, "CheckpointLine" + i, "", 14, FontStyle.Normal,
                new Vector2(0, 0.52f - 0.06f * i), new Vector2(1, 0.58f - 0.06f * i), TextAnchor.MiddleCenter);
        }

        var checkpointErrorLabel = CreateText(checkpointScreen.transform, "CheckpointErrorLabel", "", 14, FontStyle.Normal,
            new Vector2(0, 0.22f), new Vector2(1, 0.28f), TextAnchor.MiddleCenter);
        checkpointErrorLabel.color = Color.red;
        checkpointErrorLabel.gameObject.SetActive(false);

        CreateButton(checkpointScreen.transform, "BackButton", "Back",
            new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.2f));

        // Everything Maestro reads here is a fixed row so the screen never needs scrolling.
        // MaestroTestApp finds these by name and fills them in at runtime.
        var customCheckpointScreen = CreatePanel(canvas.transform, "CustomCheckpointScreen");
        customCheckpointScreen.SetActive(false);
        var row = 0;
        foreach (var name in new[]
                 {
                     "Owner", "PresentationCount", "CallbackCount", "EarlyCallbacks", "StaleCallbacks",
                     "CompletionCount", "LastCompletion", "Entitlements", "Error", "Competing"
                 })
        {
            CreateText(customCheckpointScreen.transform, name + "Label", "", 12, FontStyle.Normal,
                Row(row, 0.03f, 0.97f).Item1, Row(row++, 0.03f, 0.97f).Item2, TextAnchor.MiddleCenter);
        }
        CreateButton(customCheckpointScreen.transform, "HitCustomCheckpointButton", "Hit custom checkpoint",
            new Vector2(0.1f, 0.61f), new Vector2(0.9f, 0.66f));
        CreateButton(customCheckpointScreen.transform, "RemountCheckpointOwnerButton", "Remount checkpoint owner",
            new Vector2(0.1f, 0.61f), new Vector2(0.9f, 0.66f));
        CreateButton(customCheckpointScreen.transform, "CompeteButton", "Try competing checkpoint",
            new Vector2(0.1f, 0.10f), new Vector2(0.9f, 0.14f));
        row = 0;
        foreach (var name in new[]
                 {
                     "PaywallTitle", "PaywallCheckpointIdentifier", "PaywallOffering", "PaywallProduct", "PaywallMode",
                     "PaywallCustomString", "PaywallCustomNumber", "PaywallCustomBoolean", "PaywallPurchase"
                 })
        {
            CreateText(customCheckpointScreen.transform, name + "Label", "", 12, FontStyle.Normal,
                Row(row, 0.03f, 0.6f).Item1, Row(row++, 0.03f, 0.6f).Item2, TextAnchor.MiddleCenter);
        }
        row = 0;
        foreach (var (name, label) in new[]
                 {
                     ("BuyButton", "Buy monthly package"),
                     ("ContinueButton", "Continue checkpoint"),
                     ("CloseButton", "Close checkpoint"),
                     ("BackFromPaywallButton", "Back from custom paywall"),
                     ("UnmountCheckpointOwnerButton", "Unmount checkpoint owner")
                 })
        {
            CreateButton(customCheckpointScreen.transform, name, label,
                Row(row, 0.04f, 0.32f, 0.005f).Item1 + new Vector2(0.1f, 0),
                Row(row++, 0.04f, 0.32f, 0.005f).Item2 - new Vector2(0.1f, 0));
        }
        CreateButton(customCheckpointScreen.transform, "BackButton", "Back",
            new Vector2(0.1f, 0.04f), new Vector2(0.9f, 0.09f));

        var purchasesGO = new GameObject("Purchases");
        var purchasesComp = purchasesGO.AddComponent<Purchases>();
        purchasesComp.useRuntimeSetup = true;

        var maestroApp = purchasesGO.AddComponent<MaestroTestApp>();
        maestroApp.testCasesScreen = testCasesScreen;
        maestroApp.purchaseScreen = purchaseScreen;
        maestroApp.entitlementsLabel = entitlementsLabel;
        maestroApp.paywallResultLabel = paywallResultLabel;
        maestroApp.errorLabel = errorLabel;
        maestroApp.checkpointScreen = checkpointScreen;
        maestroApp.checkpointIdentifierLabel = checkpointIdentifierLabel;
        maestroApp.checkpointStatusLabel = checkpointStatusLabel;
        maestroApp.checkpointLineLabels = checkpointLineLabels;
        maestroApp.checkpointErrorLabel = checkpointErrorLabel;
        maestroApp.customCheckpointScreen = customCheckpointScreen;

        // Button onClick handlers are deliberately not wired here: SaveScene only
        // serializes persistent listeners, so anything added with AddListener would be
        // silently dropped. MaestroTestApp.WireButtons does it at runtime instead.

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");

        var scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true)
        };
        EditorBuildSettings.scenes = scenes;

        PlayerSettings.productName = "MaestroTestApp";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.revenuecat.automatedsdktests");
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.revenuecat.automatedsdktests");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

        Debug.Log(":: Scene setup completed successfully");
    }

    // Anchors for the row-th row of a column that starts at top and stacks rows of the given height downwards.
    static (Vector2, Vector2) Row(int row, float height, float top, float gap = 0)
    {
        var max = top - row * (height + gap);
        return (new Vector2(0, max - height), new Vector2(1, max));
    }

    static GameObject CreatePanel(Transform parent, string name)
    {
        var panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        var rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return panel;
    }

    static Text CreateText(Transform parent, string name, string text, int fontSize, FontStyle style,
        Vector2 anchorMin, Vector2 anchorMax, TextAnchor alignment)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var t = go.AddComponent<Text>();
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.alignment = alignment;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.color = Color.white;
        return t;
    }

    static GameObject CreateButton(Transform parent, string name, string label,
        Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = new Color(0.2f, 0.4f, 0.8f, 1f);
        go.AddComponent<Button>();

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(go.transform, false);
        var textRt = textGo.AddComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;
        var t = textGo.AddComponent<Text>();
        t.text = label;
        t.fontSize = 16;
        t.alignment = TextAnchor.MiddleCenter;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.color = Color.white;

        return go;
    }
}
