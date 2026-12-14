from PIL import Image, ImageDraw, ImageFont
S=256; im=Image.new('RGBA',(S,S),(0,0,0,0)); d=ImageDraw.Draw(im)
d.ellipse((8,8,S-8,S-8),fill=(170,124,42,255)); d.ellipse((22,22,S-22,S-22),fill=(222,172,76,255))
d.ellipse((8,8,S-8,S-8),outline=(255,232,170,255),width=8)
f=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',150)
b=d.textbbox((0,0),'T',font=f); w=b[2]-b[0]; h=b[3]-b[1]
d.text(((S-w)/2-b[0],(S-h)/2-b[1]),'T',font=f,fill=(40,26,8,255))
im.save('icon.ico',sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
