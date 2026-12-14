using System;
using System.Drawing;
using System.Drawing.Drawing2D;
static class IceFrame{
 public static void Draw(Graphics g,float w,float h,float size){
  var st=g.Save();
  for(int edge=0;edge<4;edge++){
   var saved=g.Save();
   if((edge&1)!=0){g.TranslateTransform(w,0);g.ScaleTransform(-1,1);}
   if(edge>=2){g.TranslateTransform(0,h);g.ScaleTransform(1,-1);}
   using(var line=new Pen(Color.FromArgb(147,197,237,255),.9f)){
    for(int j=0;j<16;j++){
     float x=j*size/16,deep=(1-x/size)*(j%4==0?.24f:.05f+(j*17%9)*.013f)*size;
     var a=new PointF(x,0);var b=new PointF(x+size*.08f,0);
     var tip=new PointF(x+size*.024f,deep);
     using(var fill=new LinearGradientBrush(a,tip,Color.FromArgb(152,186,234,255),Color.FromArgb(18,128,203,254)))g.FillPolygon(fill,new[]{a,b,tip});
     g.DrawLine(line,a,tip);
    }
    for(int j=0;j<9;j++){
     float y=j*size*.065f,d=(1-j/10f)*size*(j%3==0?.14f:.065f);
     using(var fill=new SolidBrush(Color.FromArgb(56,175,229,255)))g.FillPolygon(fill,new[]{new PointF(0,y),new PointF(d,y+d*.63f),new PointF(0,y+size*.1f)});
     g.DrawLine(line,0,y,d,y+d*.63f);
    }
   }
   g.Restore(saved);
  }
  g.Restore(st);
 }
}
