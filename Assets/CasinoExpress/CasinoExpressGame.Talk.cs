using System.Collections.Generic;
using UnityEngine;

namespace CasinoExpress
{
    public partial class CasinoExpressGame
    {
        static readonly string[] GuestHi = { "Hey, boss!", "Nice train.", "Is this legal?", "Love the place!", "Where are we headed?", "Drinks on you?", "Lucky night!" };
        static readonly string[] DealerHi={ "Evening, boss.", "Tables are hot tonight.", "All honest here. Mostly.", "Cops? What cops?", "Busy night, boss." };
        static readonly string[] WaiterLines = { "Drinks!", "Mind the tray!", "On the house.", "Champagne?" };
        static readonly string[] ByeLines = { "Goodnight!", "I'm broke...", "Same time tomorrow.", "My stop!" };
        static readonly string[] BrokeLines = { "I'm cleaned out!", "Not a cent left...", "Wallet's empty!","That's all my money.", "Broke again..." };
        static readonly string[] WinLines = { "Yes!", "Winner!", "Ha ha!", "Pay me!" };
        static readonly string[] LoseLines = { "Bust...", "No way.", "Rigged!", "Ugh." };

        static string[] PlayLines(SecType t)
        {
            return t == SecType.Blackjack ? new[] { "Hit me!", "Stand.", "Double down!", "One more card.", "Blackjack!" } :
            t == SecType.Poker ? new[] { "Raise.", "I'm all in!", "Call.", "Fold.", "Nice bluff." } :
            t == SecType.Roulette ? new[] { "All on black!", "Red 23!", "Come on, zero!", "Spin it!" } :
            t == SecType.Craps ? new[] { "Come on, seven!", "Roll 'em!","Hard eight!", "Baby needs shoes!" } :
            new[] { "Come on, cherries!", "One more pull.", "So close!","Jackpot?!" };
        }


        static string Pick(string[] a) => a[Random.Range(0, a.Length)];

        void Greet(InNpc n)
        {
            n.greet = 14f; n.faceT = 2.4f; n.faceLeft = player.localPosition.x < n.pos.x;
            greetCool= 1.6f;
            Say(n, Pick(n.role == 1 ? DealerHi : n.role == 2 ? WaiterLines : GuestHi));
        }
        void Chatter()
        {
            List<InNpc> who =new List<InNpc>();
            foreach (var n in inNpcs) if (n.state == 1 && n.role == 0) who.Add(n);
            if(who.Count == 0) return;
            Say(who[Random.Range(0, who.Count)], Pick(PlayLines(inside.type)));
        }

        class Bubble { public Transform root, follow; public float t, dur, lift; }
        readonly List<Bubble> bubbles = new List<Bubble>();

        void Say(InNpc n, string text, float dur = 2.2f,float delay=0f)
        {
            ShowBubble(n.root, text, dur, 0f, delay);
        }

        void ShowBubble(Transform follow, string text, float dur, float lift, float delay = 0f)
        {
            if (follow == null || interior == null) return;
            for (int i=bubbles.Count - 1; i >= 0; i--)
                if (bubbles[i].follow == follow) { if(bubbles[i].root) Destroy(bubbles[i].root.gameObject); bubbles.RemoveAt(i); }
            Transform r = new GameObject("bubble").transform;
            r.SetParent(interior, false);
            float h = .2f, w = text.Length*h * .56f + .3f, bh =h + .2f;
            Box(r, 0, 0, w + InkW * 2, bh + InkW * 2, Color.black, 3100);
            Box(r, 0, 0, w, bh, Color.white,3101);
            Box(r, 0, -bh / 2 - .07f, .22f, .14f, Color.black, 3100, tri).transform.localRotation = Quaternion.Euler(0, 0, 180);
            Label(r, text,0, 0, h, Ink, 3102);
            r.gameObject.SetActive(delay <= 0f);
            bubbles.Add(new Bubble { root = r, follow = follow,t = dur + delay, dur = dur, lift = lift });
        }
        void UpdateBubbles(float dt)
        {
            for (int i = bubbles.Count - 1; i >= 0; i--)
            {
                Bubble b = bubbles[i];
                b.t  = b.t - dt;
                if(b.t <= 0 || b.follow == null || b.root == null) { if (b.root) Destroy(b.root.gameObject); bubbles.RemoveAt(i); continue; }
                if(b.t > b.dur) continue;
                b.root.gameObject.SetActive(true);
                float s = b.follow.localScale.y;
                float age  = b.dur - b.t;
                b.root.localPosition = b.follow.localPosition + new Vector3(0, PersonH * s + .45f + b.lift, 0);
                b.root.localScale = Vector3.one * (age < .12f ? .6f + age / .12f * .4f : 1f);
            }
        }
    }
}
