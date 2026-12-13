using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        class Spark { public Transform t; public SpriteRenderer sr; public Vector2 v; public float life, max, spin; }
        readonly Stack<Spark> sparkPool = new Stack<Spark>();

        void AddSpark(Vector3 at, Color col, Sprite s, Vector2 v, float life, float max, float spin)
        {
            if (sparks.Count >= 500) return;
            Spark sp;
            if (sparkPool.Count > 0) { sp = sparkPool.Pop(); sp.t.gameObject.SetActive(true); }
            else { GameObject g = Box(fxRoot, 0, 0, .14f, .14f, col, 3050); sp = new Spark { t = g.transform, sr = g.GetComponent<SpriteRenderer>() }; }
            sp.t.position = at; sp.t.rotation = Quaternion.identity; sp.t.localScale = new Vector3(.14f, .14f, 1);
            sp.sr.color = col; sp.sr.sprite = s;
            sp.v= v; sp.life = life; sp.max = max; sp.spin=spin;
            sparks.Add(sp);
        }
        readonly List<Spark> sparks = new List<Spark>();
        float shake;
        float flashT;
        float dangerT;
        float moneyPunch;
        Color flashCol = Color.white;
        double shownMoney = 500;
        Vector3 lastShake;

        void Flash(Color c, float t) { flashCol = c; flashT = Mathf.Max(flashT, t); }

        void Coins(Vector3 at, int n, float power)
        {
            for(int i=0; i < n; i++)
            {
                float a = Random.Range(.35f, 2.8f), sp = Random.Range(2f, 4.5f) * power;
                AddSpark(at, i % 4 == 0 ? new Color(1f, .95f, .8f) : new Color(1f, .8f, .3f), coin, new Vector2(Mathf.Cos(a) * sp,Mathf.Sin(a) * sp + 2f), Random.Range(.5f, .8f), .8f, 0);
            }
        }

        void CarUpgraded(Section s, string text, Vector2 guiAt)
        {
            RebuildTrain();
            s.glow = 1f;
            bool newLook = Tier(s.Level) > Tier(s.Level-1);
            shake =Mathf.Max(shake, newLook ? .6f : .35f);
            Flash(newLook ? POrange : Color.white, newLook ? .45f : .3f);
            Sfx(sfxUp);
            if(newLook) Sfx(sfxThud); 
            AddPop(guiAt + new Vector2(0, -20), text, Gold, 32);
            if(newLook) AddPop(new Vector2(GW/2, SH/2-60), "NEW LOOK INSIDE: " + TierNames[Tier(s.Level)].ToUpper() + "!", POrange, 40);
            if (inside == s && interior != null)
            {
                BuildInterior(player.localPosition);
                for (int t = 0; t < s.tables; t++) Burst(interior.position + (Vector3)TablePos(t),newLook ? 60 : 34, 1f);
            }
            else if (inside == null && !mapOpen)
            {
                Vector3 at = trainRoot.position + new Vector3(CarX(s.slot), RailY + (s.floor == 1 ? HDouble * .8f : (decks[s.slot] == 2 ? HDouble * .3f : HSingle * .5f)), 0);
                Burst(at, newLook ? 90 : 40, newLook ? 1.6f : 1.2f);
                if(newLook) Coins(at, 24, 1.2f);
            }
        }

        void Burst(Vector3 at, int n, float power)
        {
            Color[] cols = { Gold, Color.white, new Color(1f, .45f, .35f), new Color(.45f, .9f, .6f) };
            for(int i = 0; i < n; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float sp=Random.Range(2.5f, 7f) * power;
                AddSpark(at, cols[i % cols.Length], coin, new Vector2(Mathf.Cos(a)*sp, Mathf.Sin(a)*sp + 3f), Random.Range(.6f, 1.1f), 1.1f, Random.Range(-720f, 720f));
            }
        }

        void UpdateJuice(float dt)
        {
            for(int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark s = sparks[i];
                s.life = s.life - dt;
                if (s.life <= 0 || s.t == null) { if (s.t) { s.t.gameObject.SetActive(false); sparkPool.Push(s); } sparks.RemoveAt(i); continue; }
                s.v.y = s.v.y - (14f * dt);
                s.v *= 1f - 1.5f * dt;
                s.t.position += (Vector3)(s.v * dt);
                s.t.Rotate(0, 0,s.spin * dt);
                float k = Mathf.Clamp01(s.life / .4f);
                s.t.localScale = new Vector3(.14f * k, .14f * k, 1);
            }
            shake = Mathf.MoveTowards(shake, 0, dt * 1.2f);
            if(flashT > 0) flashT =flashT - dt;
        }
        void LateUpdate()
        {
            cam.transform.position = cam.transform.position - lastShake;
            lastShake = shake > 0 ? (Vector3)(Random.insideUnitCircle * shake * .35f) : Vector3.zero;
            cam.transform.position = cam.transform.position + lastShake;
        }
    }
}
