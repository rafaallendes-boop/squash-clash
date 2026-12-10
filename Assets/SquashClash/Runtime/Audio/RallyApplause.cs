using System;
using System.Collections.Generic;
using SquashClash.Runtime.App;
using SquashClash.Runtime.Rally;
using UnityEngine;
namespace SquashClash.Runtime.Audio
{
    // Spec 2026-12-10-aplauso-rally-largo. RED skeleton: the public API only; no subscriptions, no clip, no source.
    public sealed class RallyApplause : MonoBehaviour
    {
        public const float Delay=.65f;
        public static readonly IReadOnlyList<float> Levels=new[]{.07f,.09f,.11f};
        public static readonly IReadOnlyList<string> LevelNames=new[]{"bajo","medio","alto"};
        public static bool On=true;
        public static int Level=1;
        public float Volume=>Levels[Level];
        public AudioClip Clip {get;private set;}
        public int Requests {get;private set;}
        public int Played {get;private set;}
        public int Cuts {get;private set;}
        public float LastVolume {get;private set;}
        public bool Sounding {get;private set;}
        public bool Pending {get;private set;}
        public Func<bool> ReplayProbe {get;set;}
        private AppBootstrap app;
        public void Initialize(AppBootstrap app){if(this.app!=null)return;this.app=app;}
        public void PointClosed(PointResult point){}
        public void Tick(float dt){}
        public void Cut(){}
    }
}
