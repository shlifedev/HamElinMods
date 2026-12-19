using System;
using System.Collections.Generic;
using UnityEngine;

namespace HamElinKit {
    // Draws the kit's icons. UiIconSet.cs holds their outlines: quadratic curves on an em box of
    // 1000 units, as in the font they come from. Each icon is filled into a texture of the exact
    // pixel size it is shown at, so it is sharp at every interface scale and the same on every
    // system. Unity cannot build a dynamic font from bytes or from a file of the mod, which is why
    // the kit does not load them as a font.
    public sealed partial class Lab {
        sealed class IconShape { public float[] X,Y; public bool[] On; public int[] Ends; }
        static IconShape[] iconShapes;
        static bool iconShapesRead;
        readonly Dictionary<int,Texture2D> iconTextures=new Dictionary<int,Texture2D>();

        // Null when the data cannot be read; every icon button then shows its text fallback (hasIcons).
        IconShape[] IconShapes() {
            if(iconShapesRead)return iconShapes;
            iconShapesRead=true;
            try {
                var d=Convert.FromBase64String(IconSetData);
                var shapes=new IconShape[IconSetGlyphs];
                var xs=new List<float>();var ys=new List<float>();var on=new List<bool>();
                int at=0;
                for(int g=0;g<shapes.Length;g++) {
                    xs.Clear();ys.Clear();on.Clear();
                    var ends=new int[d[at++]];
                    for(int c=0;c<ends.Length;c++) {
                        int n=d[at]|d[at+1]<<8;at+=2;
                        for(int i=0;i<n;i++,at+=3) {
                            int v=d[at]|d[at+1]<<8|d[at+2]<<16;
                            xs.Add((v&1023)/1000f);ys.Add((v>>10&1023)/1000f);on.Add((v>>20&1)!=0);
                        }
                        ends[c]=xs.Count;
                    }
                    shapes[g]=new IconShape{X=xs.ToArray(),Y=ys.ToArray(),On=on.ToArray(),Ends=ends};
                }
                if(at!=d.Length)throw new FormatException("The icon data has "+(d.Length-at)+" bytes left over");
                iconShapes=shapes;
            } catch(Exception ex) { Logger.LogWarning("Icons  "+ex.Message); }
            return iconShapes;
        }
        // The picture of one icon, `px` pixels square. The textures belong to the skin, which is
        // built again when the scale changes.
        Texture2D IconTexture(char code,int px) {
            int index=code-0xE000;
            if(iconShapes==null||index<0||index>=iconShapes.Length)return null;
            px=Mathf.Clamp(px,6,256);
            int key=index<<9|px;
            if(iconTextures.TryGetValue(key,out var t)&&t)return t;
            t=new Texture2D(px,px,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            t.SetPixels32(IconPixels(iconShapes[index],px));t.Apply(false,true);
            owned.Add(t);iconTextures[key]=t;
            return t;
        }
        // Coverage by signed areas: each edge adds the area to its right to the cells of the rows it
        // crosses, and a running sum along the buffer turns that into the coverage of every pixel.
        static Color32[] IconPixels(IconShape s,int n) {
            var area=new float[n*n+n+4];
            int start=0;
            foreach(int end in s.Ends) {
                int m=end-start,first=-1;
                for(int i=0;i<m&&first<0;i++)if(s.On[start+i])first=i;
                // A contour of control points only starts halfway between its last and first point.
                float sx=first>=0?s.X[start+first]*n:(s.X[start]+s.X[end-1])*0.5f*n;
                float sy=first>=0?s.Y[start+first]*n:(s.Y[start]+s.Y[end-1])*0.5f*n;
                float cx=sx,cy=sy,qx=0,qy=0;bool control=false;
                for(int i=0;i<m;i++) {
                    int k=start+(first+1+i)%m;
                    float px=s.X[k]*n,py=s.Y[k]*n;
                    if(s.On[k]) {
                        if(control)IconCurve(area,n,cx,cy,qx,qy,px,py);else IconEdge(area,n,cx,cy,px,py);
                        cx=px;cy=py;control=false;
                    } else {
                        // Two control points in a row have a point of the outline halfway between them.
                        if(control){float mx=(qx+px)*0.5f,my=(qy+py)*0.5f;IconCurve(area,n,cx,cy,qx,qy,mx,my);cx=mx;cy=my;}
                        qx=px;qy=py;control=true;
                    }
                }
                if(control)IconCurve(area,n,cx,cy,qx,qy,sx,sy);else IconEdge(area,n,cx,cy,sx,sy);
                start=end;
            }
            var pixels=new Color32[n*n];
            float sum=0;
            for(int y=0;y<n;y++) {
                // The outlines count rows from the top, a texture from the bottom.
                int row=(n-1-y)*n;
                for(int x=0;x<n;x++) {
                    sum+=area[y*n+x];
                    pixels[row+x]=new Color32(255,255,255,(byte)(Mathf.Min(1f,Mathf.Abs(sum))*255f+0.5f));
                }
            }
            return pixels;
        }
        static void IconCurve(float[] area,int n,float x0,float y0,float x1,float y1,float x2,float y2) {
            // Straight pieces that stay within a tenth of a pixel of the curve.
            float dx=x0-2*x1+x2,dy=y0-2*y1+y2;
            int steps=Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(2.5f*Mathf.Sqrt(dx*dx+dy*dy))),1,32);
            float px=x0,py=y0;
            for(int i=1;i<=steps;i++) {
                float t=(float)i/steps,u=1-t;
                float x=u*u*x0+2*u*t*x1+t*t*x2,y=u*u*y0+2*u*t*y1+t*t*y2;
                IconEdge(area,n,px,py,x,y);px=x;py=y;
            }
        }
        static void IconEdge(float[] area,int n,float x0,float y0,float x1,float y1) {
            if(y0==y1)return;
            float dir=1;
            if(y0>y1){dir=-1;float t=x0;x0=x1;x1=t;t=y0;y0=y1;y1=t;}
            float slope=(x1-x0)/(y1-y0),x=x0;
            int last=Mathf.Min(n,Mathf.CeilToInt(y1));
            for(int y=(int)y0;y<last;y++) {
                int row=y*n;
                float dy=Mathf.Min(y+1,y1)-Mathf.Max(y,y0),next=x+slope*dy,d=dy*dir;
                float left=x<next?x:next,right=x<next?next:x;
                float leftFloor=Mathf.Floor(left),rightCeil=Mathf.Ceil(right);
                int li=(int)leftFloor,ri=(int)rightCeil;
                if(ri<=li+1) {
                    float mid=0.5f*(x+next)-leftFloor;
                    area[row+li]+=d-d*mid;area[row+li+1]+=d*mid;
                } else {
                    float s=1f/(right-left),lf=left-leftFloor,rf=right-rightCeil+1;
                    float a0=0.5f*s*(1-lf)*(1-lf),am=0.5f*s*rf*rf;
                    area[row+li]+=d*a0;
                    if(ri==li+2)area[row+li+1]+=d*(1-a0-am);
                    else {
                        float a1=s*(1.5f-lf);
                        area[row+li+1]+=d*(a1-a0);
                        for(int xi=li+2;xi<ri-1;xi++)area[row+xi]+=d*s;
                        area[row+ri-1]+=d*(1-a1-(ri-li-3)*s-am);
                    }
                    area[row+ri]+=d*am;
                }
                x=next;
            }
        }
    }
}
