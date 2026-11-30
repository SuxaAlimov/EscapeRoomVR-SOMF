using System;
namespace EscapeRoom.Research
{
    public static class ResearchPixelLayout
    {
        public static void FlipRgbaRows(byte[] pixels,int width,int height)
        {
            int stride=checked(width*4);
            if(pixels==null || pixels.Length!=checked(stride*height))throw new ArgumentException("Unexpected RGBA buffer size");
            byte[] row=new byte[stride];
            for(int y=0;y<height/2;y++)
            {int top=y*stride,bottom=(height-1-y)*stride;Buffer.BlockCopy(pixels,top,row,0,stride);Buffer.BlockCopy(pixels,bottom,pixels,top,stride);Buffer.BlockCopy(row,0,pixels,bottom,stride);}
        }
    }
}
