#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public sealed class SakuraJuiceChecks : MonoBehaviour
{
    int passed;
    void Check(bool ok, string label)
    {
        File.AppendAllText("Logs/Assignment13-tests.txt", (ok ? "PASS " : "FAIL ") + label + "\n");
        if (!ok) throw new System.Exception(label);
        passed++;
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/Assignment13-tests.txt", "Editor Play Mode checks; not phone performance evidence.\n");
        SaveSystem.TestPath = Path.GetFullPath("Logs/Assignment13TestSave/progress.json");
        SaveSystem.Reload();
        SceneManager.LoadScene("Level2");
        yield return null; yield return null;
        var juice = SakuraJuice.Instance;
        Check(juice, "service created on Level2");
        var player = FindAnyObjectByType<PlayerHealth>();
        var sprite = player.GetComponent<SpriteRenderer>();
        var original = sprite.sharedMaterial;
        Check(Resources.Load<Material>("SakuraHitFlash") && Resources.Load<VolumeProfile>("SakuraJuiceVolume"), "shader material and volume included in Resources");
        player.TakeDamage(1);
        Check(Time.timeScale == 0, "player damage starts hit stop");
        Check(sprite.sharedMaterial == Resources.Load<Material>("SakuraHitFlash"), "damage uses Shader Graph");
        yield return new WaitForSecondsRealtime(.15f);
        Check(Time.timeScale == 1, "hit stop restores normal time");
        Check(sprite.sharedMaterial == original, "flash restores original shared material");
        SakuraJuice.Play(SakuraJuice.Event.Hit, player.transform.position, sprite, true);
        GameManager.Instance.SetPaused(true);
        yield return new WaitForSecondsRealtime(.1f);
        Check(Time.timeScale == 0, "hit stop does not unpause menu");
        GameManager.Instance.SetPaused(false);
        Check(Time.timeScale == 1, "resume works");
        SakuraJuice.Play(SakuraJuice.Event.Hit, player.transform.position, sprite, true);
        SakuraJuice.SetEffects(false);
        Check(Time.timeScale == 1 && sprite.sharedMaterial == original, "FX off cancels stop and flash");
        Check(juice.GetComponent<Volume>().weight == 0, "FX off disables volume");
        SakuraJuice.SetEffects(true);
        yield return new WaitForSecondsRealtime(.7f);
        foreach (SakuraJuice.Event cue in System.Enum.GetValues(typeof(SakuraJuice.Event)))
        {
            SakuraJuice.Play(cue, player.transform.position);
            bool alive = false;
            foreach (var ps in juice.GetComponentsInChildren<ParticleSystem>()) alive |= ps.particleCount > 0;
            Check(alive, cue + " emits particles");
            yield return new WaitForSecondsRealtime(.75f);
        }
        for (int i = 0; i < 100; i++) SakuraJuice.Play(SakuraJuice.Event.Death, player.transform.position);
        Check(juice.GetComponentsInChildren<ParticleSystem>().Length == 12, "100 bursts keep fixed 12-system pool");
        SakuraJuice.Play(SakuraJuice.Event.Hit, player.transform.position, sprite, true);
        juice.enabled = false;
        Check(Time.timeScale == 1, "disable restores owned hit stop");
        SceneManager.LoadScene("BossFight");
        yield return null; yield return null;
        Check(SakuraJuice.Instance, "service recreated in boss scene");
        var boss = FindAnyObjectByType<BossController>();
        boss.TakeDamage(1);
        Check(Time.timeScale == 0, "boss damage starts strong impact");
        GameManager.Instance.FinishLevel();
        yield return new WaitForSecondsRealtime(.15f);
        Check(Time.timeScale == 0, "victory remains stopped after impact");
        File.AppendAllText("Logs/Assignment13-tests.txt", "TOTAL PASS: " + passed + "\n");
        UnityEditor.EditorApplication.isPlaying = false;
    }
}
#endif
