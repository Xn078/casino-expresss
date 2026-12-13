using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        AudioSource sfx;
        AudioSource music;
        AudioSource trainSfx;
        AudioSource voice; 
        AudioSource alarm;
        float alarmT;
        AudioClip sfxDepart, sfxWhistle, voStopNear;
        float trainFade = -1f;
        AudioClip sfxUp, sfxClick, sfxBuy, sfxTick, sfxWarn, sfxThud, sfxHorn,sfxCoin, sfxNotch, sfxCreak, sfxSnap;

        AudioClip Tone(string n, float[] freqs, float noteLen, float decay, float vol)
        {
            const int rate = 44100;
            int len = (int)(rate*(noteLen * freqs.Length + .3f));
            var d = new float[len];
            for(int k = 0; k < freqs.Length; k++)
            {
                int start = (int)(k * noteLen * rate);
                for (int j = start; j < len; j++)
                {
                    float t=(j - start) / (float)rate;
                    float env = Mathf.Exp(-t * decay);
                    d[j] = d[j] + ((Mathf.Sin(2 * Mathf.PI * freqs[k] * t) + .3f * Mathf.Sin(4*Mathf.PI * freqs[k] * t)) * env * vol);
                }
            }
            AudioClip clip=AudioClip.Create(n, len,1, rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        void InitSounds()
        {
            if (FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            GameObject sgo= new GameObject("Sfx"); sgo.transform.SetParent(transform, false);
            sfx  = sgo.AddComponent<AudioSource>();
            sfx.volume = SfxVol;
            var sfxSoft = sgo.AddComponent<AudioLowPassFilter>();
            sfxSoft.cutoffFrequency = SfxCutoff; sfxSoft.lowpassResonanceQ = 1f;
            AudioClip track = Resources.Load<AudioClip>("Audio/music_track2");
            if (track == null) track = Resources.Load<AudioClip>("Audio/music_track1");
            if(track != null)
            {
                GameObject mgo =new GameObject("Music"); mgo.transform.SetParent(transform, false);
                music = mgo.AddComponent<AudioSource>();
                music.clip = track; music.loop = true; music.volume = MusicVol; music.playOnAwake = false;
                music.Play();
            }
            sfxUp =Stock("sfx_levelup", () => Tone("levelup", new[] { 523f, 659f, 784f, 1047f,1319f }, .06f, 7f, .18f));
            sfxClick = Stock("sfx_click", () => Tone("click", new[] { 880f }, .02f, 38f, .22f));
            sfxBuy = Stock("sfx_buy", () => Tone("buy",new[] { 660f, 990f }, .055f, 12f, .2f));
            sfxTick =Stock("sfx_tick", () => Tone("tick", new[] { 330f }, .02f,30f, .12f));
            sfxWarn=Stock("sfx_warn", () => Tone("warn", new[] { 440f, 330f,440f, 330f },.09f, 10f, .2f));
            sfxThud = Stock("sfx_thud", () => Tone("thud", new[] { 70f, 55f }, .05f, 9f, .45f));
            sfxHorn = Stock("sfx_horn", () => Tone("horn", new[] { 220f, 277f, 330f }, .0f,2.5f, .14f));
            sfxCoin = Stock("sfx_coin", () => Tone("coin", new[] { 1318f, 1760f }, .035f, 22f, .07f));
            sfxNotch = Stock("sfx_notch", () => Tone("notch", new[] { 240f, 160f }, .025f, 30f, .32f));
            sfxCreak = Stock("sfx_creak", () => Tone("creak", new[] { 92f, 87f, 95f }, .07f, 5f, .16f));
            sfxSnap = Stock("sfx_snap", () => Tone("snap", new[] { 1600f, 1100f, 520f, 160f, 60f }, .02f, 16f, .38f));
            sfxDepart = Stock("sfx_depart", null);
            sfxWhistle =Stock("sfx_whistle", null);
            voStopNear = Stock("vo_stop_near", null);
            trainSfx = gameObject.AddComponent<AudioSource>(); trainSfx.playOnAwake = false; 
            voice = gameObject.AddComponent<AudioSource>(); voice.playOnAwake = false;
            var ago = new GameObject("Alarm"); ago.transform.SetParent(transform, false);
            alarm = ago.AddComponent<AudioSource>(); alarm.playOnAwake = false;
        }
        const float AlarmFor = 12f;
        bool InDanger
        {
            get { return !caught && phase == Phase.Docked && !raided && CopCouldReach(); }
        }

        void PlayAlarm()
        {
            if (alarm == null || sfxWarn == null) return; 
            if(!alarm.isPlaying) { alarm.clip = sfxWarn; alarm.Play(); }
            alarm.volume = SfxVol;
            alarmT = 0f;
        }

        void UpdateAlarm(float dt)
        {
            if (alarm == null) return;
            bool danger=InDanger;
            if (danger && !alarm.isPlaying) PlayAlarm();
            if (!alarm.isPlaying) return;
            alarmT =alarmT + dt;
            bool fade;
            if (caught) fade = alarmT > AlarmFor;
            else fade=!danger;
            if (!fade) { alarm.volume = SfxVol; return; }
            alarm.volume = Mathf.MoveTowards(alarm.volume, 0f, dt * SfxVol / (caught ? 2f : .8f));
            if(alarm.volume <= 0f) alarm.Stop();
        }

        static AudioClip Stock(string name, System.Func<AudioClip> fallback)
        { 
            var c = Resources.Load<AudioClip>("Audio/" + name);
            return c != null ? c : fallback != null ? fallback() : null;
        }

        const float MusicVol = .35f, MusicDuck=.12f;
        const float SfxVol=.6f;
        const float SfxCutoff = 5000f;

        void UpdateAudio(float dt)
        {
            UpdateAlarm(dt);
            if (trainSfx != null && trainFade >= 0f)
            {
                trainFade -= dt;
                trainSfx.volume = Mathf.Clamp01(trainFade / 2f);
                if (trainFade <= 0f) { trainSfx.Stop(); trainFade = -1f; }
            }
            if (music != null)
            {
                float target = voice != null && voice.isPlaying ? MusicDuck : MusicVol;
                music.volume = Mathf.MoveTowards(music.volume, target, dt * .8f);
            }
        }

        void SfxPitch(AudioClip c, float pitch)
        {
            if (sfx == null || c == null) return;
            sfx.pitch =pitch;
            sfx.PlayOneShot(c);
        }

        void Sfx(AudioClip c, float pitchJitter = 0f)
        {
            if (sfx == null || c == null) return;
            sfx.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            sfx.PlayOneShot(c);
        }
    }
}
