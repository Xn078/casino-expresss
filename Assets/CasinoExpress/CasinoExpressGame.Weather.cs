using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        readonly List<float> carTop =new List<float>();

        void BuildWeather()
        {
            weather = new GameObject("Weather").transform;
            Box(weather, 0, 0, 160,50, new Color(.58f, .69f, .78f, .22f), 150);
            Box(weather, 0, 4.5f, 160, 14f, new Color(.78f, .85f, .9f, .45f), 151, fogGrad);

            var mat = snowMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = dot.texture };
            const float Slant = .47f;
            flakes = new[]
            {
                MakeSnow("SnowFar",   9000,24f, .02f, .05f, .55f, 1.0f, .78f * Slant, .35f, 0f, false, 140, false),
                MakeSnow("SnowMid",   5000, 11f, .05f, .10f, 1.5f, 2.3f,1.9f * Slant, .8f,  0f, true,  210, false),
                MakeSnow("SnowGusts", 2500, 4.5f, .015f, .03f, .6f, 1.1f, .85f * Slant, .45f, 0f,true, 215, true),
                MakeSnow("SnowNear",   500,5f, .18f, .42f, 3.5f, 5.5f, 4.5f * Slant, .3f,  0f, true,  320, false),
            };
            foreach (ParticleSystem ps in flakes) ps.GetComponent<ParticleSystemRenderer>().material = mat;

            GameObject pg=new GameObject("RoofPowder");
            pg.transform.SetParent(weather, false);
            powder = pg.AddComponent<ParticleSystem>();
            powder.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule pm = powder.main;
            pm.loop = true;
            pm.playOnAwake = false;
            pm.maxParticles = 4000;
            pm.startSpeed = 0f;
            pm.startColor =new Color(1f, 1f, 1f, .85f);
            pm.gravityModifier = .08f;
            pm.simulationSpace = ParticleSystemSimulationSpace.World;
            var pe = powder.emission;
            pe.enabled = false;
            var pc = powder.colorOverLifetime;
            pc.enabled=true;
            Gradient pgr=new Gradient();
            pgr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                        new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.7f, .5f), new GradientAlphaKey(0, 1) });
            pc.color=pgr;
            ParticleSystem.SizeOverLifetimeModule psz = powder.sizeOverLifetime;
            psz.enabled = true;
            psz.size = new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0, 1, 1, 2.2f));
            ParticleSystemRenderer pr = pg.GetComponent<ParticleSystemRenderer>();
            pr.material = mat;
            pr.sortingOrder = 8;
            powder.Play();
        }

        ParticleSystem MakeSnow(string n, int max, float life, float sMin, float sMax, float fMin, float fMax, float wind,
            float alpha, float noise, bool stretch, int order, bool fill, Transform parent = null)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent != null ? parent : weather, false);
            go.transform.localPosition = new Vector3(-6f, fill ? 0 : 8.5f, 0);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true; 
            main.prewarm = true;
            main.maxParticles = max;
            main.startLifetime =new ParticleSystem.MinMaxCurve(life * .8f, life);
            main.startSpeed =0;
            main.startSize= new ParticleSystem.MinMaxCurve(sMin, sMax);
            main.startColor=new ParticleSystem.MinMaxGradient(new Color(1, 1, 1, alpha * .6f), new Color(1, 1, 1, alpha));
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.simulationSpace =ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime=max / life;

            ParticleSystem.ShapeModule sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(80f, fill ? 18f : .2f, .1f);

            var vel = ps.velocityOverLifetime; 
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(wind*.7f, wind * 1.3f);
            vel.y= new ParticleSystem.MinMaxCurve(-fMax, -fMin);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var nz = ps.noise;
            nz.enabled = noise > 0f;
            nz.strength = noise;
            nz.frequency=.35f;
            nz.scrollSpeed = .4f;
            nz.octaveCount = 2;
            nz.quality = ParticleSystemNoiseQuality.Medium;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0),new GradientAlphaKey(1, .08f), new GradientAlphaKey(1, .85f), new GradientAlphaKey(0, 1) });
            col.color = g;

            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sortingOrder = order;
            if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale=fill ? .06f : .035f; r.lengthScale = 1.2f; }
            ps.Play();
            return ps;
        }

        void UpdateWeather(float dt)
        {
            float gust = Mathf.PerlinNoise(Time.time * .12f, 3.3f)*2f - .6f;
            groundSnow=Mathf.Min(.85f, groundSnow+dt / 150f);
            floorSr.color = Color.Lerp(FloorCol, SnowFloor, groundSnow);

            float loss = phase == Phase.Departing || (phase == Phase.Arriving && trainX > 8f) ? .04f : phase == Phase.Traveling ? .015f : 0f;
            for (int i =0; i < Cars && i < piles.Count; i++)
            {
                snow[i] = Mathf.Clamp(snow[i] + (loss > 0f ? -loss : .006f * (1f + gust * .5f)) * dt, 0f, .5f);
                float t = snow[i] / .5f;
                foreach (Pile p in piles[i])
                {
                    float g = Mathf.Clamp01((t - p.thr) / .3f);
                    bool on=g > .002f;
                    if (p.sr.enabled != on) p.sr.enabled = on;
                    if (on) p.t.localScale=new Vector3(p.w * (.5f + .5f * g), PatchH * p.k * Mathf.Pow(g, .7f) / PatchSprH, 1);
                }
                if(loss > 0f && t > .01f) BlowPowder(piles[i], t, dt);
            }
        }

        void BlowPowder(List<Pile> roof, float t, float dt)
        {
            if(powder == null) return;
            bool open = phase == Phase.Traveling;
            float speed;
            if (open) speed = 14f;
            else speed = trainVel;
            float want = dt * 90f * t * Mathf.Clamp01(speed / 8f);
            int n = (int)want+(Random.value < want - (int)want ? 1 : 0);
            for (int k  = 0; k < n; k++)
            {
                var p = roof[Random.Range(0, roof.Count)];
                if (!p.sr.enabled) continue;
                Vector3 s=p.t.localScale;
                var at = p.t.position + new Vector3(Random.Range(-.45f, .45f) * s.x, Random.Range(.2f, 1f) * s.y * PatchSprH, 0);
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                {
                    position = at,
                    velocity = open ? new Vector3(Random.Range(6f, 11f),Random.Range(.1f,.7f), 0) : new Vector3(Random.Range(.2f, 1.2f), Random.Range(.2f, .8f), 0),
                    startSize = Random.Range(.025f, .07f),
                    startLifetime = Random.Range(.9f, 1.8f),
                    applyShapeToPosition = false,
                };
                powder.Emit(ep, 1);
            }
        }
    }
}
