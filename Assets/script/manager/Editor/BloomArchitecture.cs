#if UNITY_EDITOR
using UnityEngine;

namespace CleanBloom.EditorTools
{
    public static partial class BloomScenery
    {
        static void Daisy(Transform p, Vector3 pos, float radius, Vector3 normal)
        {
            var basis = Quaternion.FromToRotation(Vector3.forward, normal.normalized);
            for (int i = 0; i < 6; i++)
            {
                Quaternion q = basis * Quaternion.Euler(0, 0, i * 60);
                Ball(p, pos + q * Vector3.up * (.58f * radius), V(.635f,.84f,.35f) * radius,
                    "FFFAE9", q.eulerAngles);
            }
            Ball(p, pos + basis * Vector3.forward * (.14f * radius),
                V(.735f,.735f,.39f) * radius, "FFBB21", basis.eulerAngles);
        }

        static void Vine(Transform p, Vector3 pos, float length)
        {
            int n = Mathf.Max(5, Mathf.CeilToInt(length / .094f));
            Vector3 last = pos;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i/n;
                var current = pos + V(.044f*Mathf.Sin(t*9), -length*t, .035f*Mathf.Cos(t*6));
                if (i > 0) Beam(p,last,current,.012f,"63943D");
                int sign = i%2 == 0 ? 1 : -1;
                var delta = V(sign*.063f,-.073f,.045f*Mathf.Cos(i*1.38f)) * (1.25f - .5f*t);
                Ball(p,current + delta,V(.16f,.25f,.094f)*(1.24f-.56f*t),i%3==0 ? "B5D548" : "86C744",
                    Quaternion.FromToRotation(Vector3.up,delta).eulerAngles);
                last = current;
            }
        }

        static void Plant(Transform p, Vector3 pos, float size)
        {
            Vector2 R(float r,float h) => new Vector2(r,h)*size;
            Lathe(p, pos, "FFD6AB", R(0,0), R(.19f,0), R(.235f,.035f), R(.273f,.16f), R(.252f,.315f),
                R(.225f,.368f), R(.194f,.38f), R(.175f,.362f), R(.172f,.33f));
            Cylinder(p, pos+V(0,.33f*size,0),.18f*size,.02f*size,"715138");
            Vector3 facing = p.InverseTransformDirection(-p.TransformPoint(pos));
            facing.y = 0;
            if (facing.sqrMagnitude < .001f) facing = Vector3.forward;
            Daisy(p, pos + (.264f*facing.normalized + .19f*Vector3.up)*size,.094f*size,facing);
            for (int i=0; i<11; i++)
            {
                var turn = Quaternion.Euler(0, i*137.5f, 0);
                var direction = turn * Quaternion.Euler(i < 7 ? 44 + 6*(i%3) : (i==10 ? 0 : 19),0,0);
                float length = i < 7 ? .51f : .65f;
                var center = V(0,.339f,0) + direction * Vector3.up * (length*.5f);
                Ball(p, pos + center*size, V(.207f,length,.122f)*size, i%3==0 ? "B8D938" : i%3==1 ? "8FCB3E" : "559C40", direction.eulerAngles);
            }
        }

        static void Outside(Transform root, bool pier)
        {
            var sky = Group(root, "Cloudbanks");
            for (int i=0; i<12; i++)
            {
                float a = i * Turn / 12f + .065f;
                Vector3 radial = V(Mathf.Cos(a),0,Mathf.Sin(a));
                var cloud = Group(sky,"Cloud",radial*61f + Vector3.up*(9.7f + 4.3f*Mathf.Cos(i*8.7f)),
                    Quaternion.LookRotation(radial).eulerAngles);
                for (int j=-2;j<=2;j++)
                {
                    float h = 4.8f - .75f * j*j + Mathf.Sin(i*3 + j*7)*1.4f;
                    Ball(cloud, V(j*2.14f,h*.34f,0), V(5.8f,h+1.2f,4.9f), "FFFFFF");
                }
            }
            if (pier) return;
            var bed = Group(root, "Daisy garden");
            Box(bed,V(0,-.11f,0),V(50,.15f,50),"BADF63");
            for(int i=0;i<34;i++)
            {
                float a = Turn * (i+.5f)/34;
                Vector3 dir = V(Mathf.Cos(a),0,Mathf.Sin(a));
                float radius = 1f / Mathf.Max(Mathf.Abs(dir.x)/6,Mathf.Abs(dir.z)/3.5f);
                var bush = dir * (radius + 3f);
                float y = .97f + .41f * Mathf.Sin(i*5.1f);
                Ball(bed, bush, V(4.6f, y*2, 4.3f), i%2==0 ? "ABD954" : "96D24E");
                Ball(bed, bush+dir*2.3f, V(4.4f,3.63f+1.25f*Mathf.Sin(i*4.1f),4.7f),i%2==0 ? "89C65B" : "B1DC62");
                if (i%2==0)
                    Ball(bed, bush+dir*6, V(7.1f,4.8f+1.52f*Mathf.Sin(i*4.3f),6f),"67B976");
                Vector3 blossom = bush + Vector3.up*(1.55f+.38f*Mathf.Sin(i*4.2f)) - dir*1.28f;
                Vector3 stem = V(blossom.x,0,blossom.z);
                Beam(bed,stem,blossom,.023f,"619B34");
                Daisy(bed,blossom,.22f+.062f*Mathf.Sin(i),-dir);
                var second = blossom + .42f*Vector3.Cross(dir,Vector3.up) + .24f*Vector3.up;
                Beam(bed,stem,second,.018f,"619B34");
                Ball(bed,blossom-.32f*Vector3.up,V(.1f,.12f,.39f),"87BC41",V(32,-a*Mathf.Rad2Deg,0));
                Daisy(bed,second,.161f,-dir);
            }
        }

        static void Architecture(Transform root, bool laundry)
        {
            string wall = laundry ? "97CDF0" : "FFC09B";
            string trim = laundry ? "77B8E6" : "DE8149";
            string frame = laundry ? "BFE7FF" : "B9CA85";
            var shell = Group(root, "Plaster and ceiling");
            Box(shell,V(0,3.91f,0),V(12.3f,.22f,7.3f),laundry ? "EAF7FF" : "FFD1AC");
            for(int s=-1;s<=1;s+=2)
            {
                var end = Group(shell,"Garden window",V(s*6,0,0),V(0,-90*s,0));
                var side = Group(shell,"Side",V(0,0,3.5f*s),V(0,s>0 ? 180 : 0,0));
                Window(end, 3.5f, 0, 1.54f);
                Window(side, 6f, laundry ? -s*3.89f : 2.91f, 1.14f);
                Trim(end,7,laundry,trim);
                Trim(side,12,laundry,trim);
                if (laundry)
                    for(int sign=-1;sign<=1;sign+=2) Sconce(end,V(sign*2.17f,2.44f,0));
            }

            void Window(Transform parent, float half, float offset, float w)
            {
                var end = Group(parent,"Arch",V(offset,0,0));
                const float sill=1.08f, spring=2.12f, rise=1.26f;
                Box(end,V(-offset,sill*.5f,-.10f),V(2*half,sill,.20f),wall);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    float span = half-sign*offset;
                    Box(end,V(sign*(w+span)*.5f,(3.8f+sill)*.5f,-.1f),V(span-w,3.8f-sill,.2f),wall);
                    Box(end,V(sign*w,(spring+sill)*.5f,.008f),V(.142f,spring-sill,.19f),frame,.024f);
                }
                Vector3[] arch = new Vector3[33];
                for (int j=0; j<arch.Length; j++)
                {
                    float a = Mathf.PI*j/(arch.Length-1);
                    Vector3 point = V(-w*Mathf.Cos(a),spring+rise*Mathf.Sin(a),0);
                    arch[j] = point;
                    if (j==0) continue;
                    Vector3 prev = arch[j-1], u = V(prev.x,3.8f,0), v=V(point.x,3.8f,0);
                    Triangle(end,prev,u,point,wall);
                    Triangle(end,u,v,point,wall);
                }
                Tube(end,arch,.086f,frame);
                Box(end,V(0,sill,.036f),V(w*2+.35f,.133f,.283f),frame,.032f);
                Box(end,V(0,spring,0),V(2*w,.083f,.094f),frame,.013f);
                Box(end,V(0,(sill+spring+rise)*.5f,0),V(.092f,spring+rise-sill,.093f),frame,.016f);
            }
            var ceiling = Group(root,laundry ? "Ceiling trim" : "Beech vaults");
            for (int x=-5;x<=5;x+=2)
            {
                if (laundry)
                {
                    Box(ceiling,V(x,3.775f,0),V(.093f,.08f,7), "8FCCED",.016f);
                    continue;
                }
                var arch = new Vector3[25];
                for (int j=0;j<arch.Length;j++)
                {
                    float a = Mathf.PI*j/(arch.Length-1);
                    arch[j] = V(x,2.5f+.99f*Mathf.Sin(a),3.47f*Mathf.Cos(a));
                }
                Tube(ceiling,arch,.135f,"E58B50");
                for (int sign=-1;sign<=1;sign+=2)
                    Box(ceiling,V(x,2.47f,sign*3.399f),V(.32f,.14f,.201f),trim,.021f);
            }
            if (!laundry)
            {
                Box(ceiling,V(0,3.665f,0),V(12,.28f,.222f),trim,.035f);
                foreach(int sign in new[]{-1,1})
                    Box(ceiling,V(0,3.67f,3.385f*sign),V(12,.26f,.23f),trim,.032f);
            }
        }

        static void Trim(Transform wall, float width, bool laundry,string trim)
        {
            if(laundry)
            {
                Box(wall,V(0,.49f,.022f),V(width,.98f,.05f),"9DD4F6");
                for (float x=-width*.5f+.32f;x<width*.5f;x+=.32f)
                    Box(wall,V(x,.5f,.047f),V(.013f,.9f,.008f),"7AB7E2");
                Box(wall,V(0,.98f,.037f),V(width,.091f,.114f),"B2E1FF",.021f);
            }
            Box(wall,V(0,.062f,.042f),V(width,.124f,.098f),trim,.012f);
        }

        static void Sconce(Transform wall, Vector3 pos)
        {
            var p = Group(wall,"Apricot sconce",pos);
            Box(p,V(0,.14f,.05f),V(.155f,.36f,.1f),"EC8225",.04f);
            Tube(p,new[]{V(0,.21f,.07f),V(0,.35f,.16f),V(0,.36f,.25f),V(0,.31f,.34f),V(0,.18f,.35f)},.037f,"FF9F38");
            Ball(p,V(0,.127f,.35f),V(.42f,.25f,.42f),"FF9C2E");
            Torus(p,V(0,.055f,.35f),.21f,.021f,"FFBE63");
            Glow(p,V(0,.01f,.35f),V(.295f,.286f,.295f),"FFF3A1");
        }
    }
}
#endif
