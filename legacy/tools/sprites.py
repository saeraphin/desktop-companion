SIT = [
"..K.......K.....",
".KPK.....KPK....",
".KOOKKKKKOOK....",
".KOOoOoOoOOK....",
"KOOEKOOOEKOOK...",
"KOOEKOOOEKOOK...",
"KOWOOOPOOOWOK...",
".KWWWKWKWWWK....",
"..KKWWWWWKK.....",
"..KOWWWWWOK.....",
".KOOWWWWWOOK..K.",
".KoOWWWWWOoK.KOK",
".KOOOWWWOOOK.KOK",
".KoOKOOOKOoKKOK.",
".KWWKWWWKWWKOK..",
"..KKKKKKKKKKK...",
]
BLINK = list(SIT); BLINK[4] = "KOOOOOOOOOOOK..."; BLINK[5] = "KOOKKOOOKKOOK..."
HAPPY = list(SIT); HAPPY[4] = "KOOKKOOOKKOOK..."; HAPPY[5] = "KOKOOKOKOOKOK..."

WALK1 = [
"....................",
"..............K...K.",
".KK..........KPK.KPK",
"KOK..........KOOOOOK",
"KOK..........KOOEKOK",
"KOK..........KOOOWWP",
".KOK.KKKKKKKKKOOWWWK",
"..KOOOoOOoOOoOKWWWK.",
"...KOOoOOoOOoOOOKK..",
"...KOOOOOOOOOOOWK...",
"...KOOOOOOOOOOWWK...",
"...KOOKKKKKKKOWWK...",
"...KOK......KOK.....",
"...KOK.......KOK....",
"..KWK.......KWWK....",
"..KK.........KK.....",
]
WALK2 = WALK1[:12] + [
"....KOK....KOK......",
".....KOK...KOK......",
".....KWWK..KWK......",
"......KK....KK......",
]
SLEEP = [
"....................",
"....................",
"....................",
"....................",
"....................",
"....................",
"......KKKKKKKK......",
"....KKOOoOOoOOKK.K.K",
"...KOOoOOoOOoOOKPKPK",
"..KOOOOOOOOOOOOKOOOK",
"..KOoOOOOOOOOOKOOOOK",
".KOOOOOOOOOOOOKKKOOK",
".KOOOOOOOOOOOKOWWWK.",
".KKKOOOOOOOOOKWWWK..",
"..KOKKKKKKKKKKKKK...",
"...KK...............",
]
PAL = {'K':(16,16,16),'O':(240,150,50),'o':(196,100,24),'W':(255,255,255),
       'P':(255,140,170),'E':(80,200,90)}

if __name__ == "__main__":
    from PIL import Image
    frames = {'sit':SIT,'blink':BLINK,'happy':HAPPY,'walk1':WALK1,'walk2':WALK2,'sleep':SLEEP}
    S=8; W=sum(len(f[0])+2 for f in frames.values())
    img = Image.new('RGB',(W*S,18*S),(0,128,128))
    x=1
    for n,f in frames.items():
        assert len(f)==16, n
        for r,row in enumerate(f):
            assert len(row)==len(f[0]), (n,r,len(row))
            for c,ch in enumerate(row):
                if ch in PAL:
                    for dx in range(S):
                        for dy in range(S):
                            img.putpixel(((x+c)*S+dx,(r+1)*S+dy),PAL[ch])
        x+=len(f[0])+2
    import os; img.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'preview.png'))
