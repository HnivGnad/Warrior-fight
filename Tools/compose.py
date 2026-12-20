"""Rebuild the original mono chiptune loops and effect bank with Python + NumPy."""
from pathlib import Path
import numpy as np
import wave

OUT = Path(__file__).resolve().parents[1]/'Assets/Resources/Chip'
OUT.mkdir(parents=True,exist_ok=True)
SR = 22050
rng = np.random.default_rng(3841)

def wavefile(name, data, level=.86):
    data = np.tanh(data)
    data *= level/max(.1,np.max(abs(data)))
    with wave.open(str(OUT/(name+'.wav')), 'wb') as f:
        f.setparams((1,2,SR,0,'NONE',''))
        f.writeframes(np.rint(data*32767).astype('<i2').tobytes())

def voice(kind, hz, seconds, glide=0, fade=0):
    t = np.arange(max(1,round(seconds*SR)))/SR
    u = t/seconds
    p = np.cumsum(hz*2**((glide*u+np.sin(t*32)*np.minimum(t,.4)*.21)/12))/SR
    if kind=='noise':
        a = rng.uniform(-1,1,len(t))
        a = np.convolve(a,np.ones(max(1,int(4500/hz))),'same')
        a /= np.sqrt(max(1,int(4500/hz)))
    elif kind=='bell':
        a = .72*np.sin(6.283*p)+.23*np.sin(6.283*p*2.01)+.12*np.sin(6.283*p*3)
    elif kind=='tri':
        a = 1-4*abs(p%1-.5)
    else:
        width = .24 if kind=='reed' else .5
        a = np.where(p%1<width,1-width,-width)
        a = np.convolve(a,[.1,.2,.4,.2,.1],'same')
    return a*np.minimum(1,t/.004)*np.minimum(1,(seconds-t)/min(seconds*.35,.07))*np.exp(-fade*u)

# Each row holds the tempo, tonic, chord roots and two answering melodic phrases.
scores = {
 'Home':(86,50,[0,5,3,6,0,2,5,4],[4,7,9,8,7,4,2,3,4,6,7,4,3,1,2,0]),
 'Village':(94,48,[0,5,2,6,0,3,5,4],[7,4,5,4,2,0,2,3,4,7,6,4,2,1,0,-1]),
 'Grove':(78,52,[0,2,3,5,0,6,3,4],[9,11,8,7,4,6,7,9,11,9,8,4,5,4,2,4]),
 'Ruins':(72,45,[0,6,5,3,2,0,5,4],[7,6,2,3,4,2,0,-1,2,4,6,7,4,3,1,0]),
 'VillageFight':(137,48,[0,0,5,6,3,2,5,4],[7,4,7,9,8,7,6,4,5,7,4,3,2,4,1,4]),
 'GroveFight':(144,52,[0,3,5,2,0,6,5,4],[4,7,9,11,9,8,7,4,6,8,7,5,4,2,0,1]),
 'RuinsFight':(126,45,[0,5,6,3,0,2,1,4],[7,6,4,6,7,9,7,4,5,3,1,3,4,2,1,-1]),
 'Captain':(155,48,[0,5,0,6,3,5,1,4],[7,7,4,2,3,4,6,4,7,9,11,8,7,6,4,1]),
 'Warden':(149,47,[0,1,5,3,6,3,1,4],[11,8,7,4,5,4,1,2,4,7,9,8,7,5,4,1]),
 'Regent':(134,45,[0,0,6,5,1,0,3,4],[0,4,7,6,4,3,1,0,4,5,8,7,6,4,2,1])
}
# Beats per bar, lead, melodic onsets and lengths, bass accents, snare accents.
parts = {
 'Home':(4,'tri',[(0,1.45),(1.5,.43),(2,1.8)], [0,2],[]),
 'Village':(3,'bell',[(0,.91),(1.5,.38),(2,.8)], [0],[]),
 'Grove':(3,'reed',[(.5,.42),(1,1.22),(2.5,.43)], [0,1.5],[]),
 'Ruins':(4,'bell',[(0,2.35),(2.75,1.15)], [0],[]),
 'VillageFight':(4,'square',[(0,.62),(.75,.24),(1,.48),(2,1.33)], [0,1.5,2,3.5],[1,3]),
 'GroveFight':(3,'reed',[(.5,.38),(1,.37),(1.5,.69),(2.5,.35)], [0,1,1.5,2.5],[1.5]),
 'RuinsFight':(4,'bell',[(0,.8),(1,.62),(5/3,.28),(2,1.62)], [0,2/3,2,8/3],[2]),
 'Captain':(4,'reed',[(0,.38),(.5,.38),(1,1.4),(3,.6)], [0,.5,1.5,2,2.5],[1,2.75,3,3.5,3.75]),
 'Warden':(5,'tri',[(0,1.28),(1.5,.38),(2,.73),(3,1.83)], [0,1,2.5,3,4],[2,4.5]),
 'Regent':(3,'square',[(0,1.25),(1.5,.36),(2,.8)], [0,.75,1.5,2.25],[1.5,2.75])
}
for name,(tempo,key,chords,phrase) in scores.items():
    meter,lead,melody,bass,snare=parts[name]
    fight=bool(snare)
    boss=name in ('Captain','Warden','Regent')
    beat=60/tempo
    buf=np.zeros(round(SR*beat*meter*16))
    scale=[0,1 if boss else 2,3,5,7,8,10]
    def add(pos,a):
        start=round(pos*beat*SR)%len(buf)
        n=min(len(a),len(buf)-start)
        buf[start:start+n]+=a[:n]
        if n<len(a): buf[:len(a)-n]+=a[n:]
    def note(pos,degree,length,vol,kind,decay=1,echo=0):
        midi=key+12*(degree//7)+scale[degree%7]
        a=vol*voice(kind,440*2**((midi-69)/12),beat*length,0,decay)
        add(pos,a)
        if echo:
            add(pos+echo,a*.28)
            add(pos+2*echo,a*.095)
    for bar in range(16):
        b=bar*meter
        r=chords[bar%8]
        for j,at in enumerate(bass):
            degree=r-7+(4 if j%2 else 0)
            note(b+at,degree,.44 if fight else meter/len(bass),.28,'tri',1.65)
            if fight:
                add(b+at,.39*voice('tri',183 if name=='Warden' else 128,.22,-21,3))
                if boss: note(b+at,degree,.34,.18,'square',2)
        for at in snare:
            add(b+at,.28*voice('noise',850 if name=='Warden' else 3250,.14,0,4))
            add(b+at,.21*voice('tri',217,.12,-12,3))
        if name=='Village':
            for off in (1,2):
                for i in (2,4): note(b+off,r+i,.78,.136,'tri',4)
        elif name in ('Grove','GroveFight'):
            for j,i in enumerate((0,4,7,2,6,9)):
                note(b+j/2,r+i,.72,.12,'bell',3)
        elif name in ('Ruins','RuinsFight','Regent'):
            for i in (0,4): note(b,r+i,meter,.11,'tri',.48)
            if fight:
                for j in range(meter*3):
                    note(b+j/3,r+[0,4,7,9,7,4][j%6],.31,.13,'tri',2)
        elif name=='Warden':
            for at in (.5,1.5,3.5,4.5): note(b+at,r+7,.44,.21,'reed',3)
        else:
            for j,i in enumerate((0,2,4,7,9,7,4,2)):
                if bar%2 or j<5: note(b+j/2,r+i,.68,.12,'bell',2)
        for j,(at,dur) in enumerate(melody):
            if bar%4==3 and j>0: continue
            if name=='Grove' and bar%4==2: continue
            deg=phrase[(bar*len(melody)+j)%16]+(2 if bar>=8 and j==1 else 0)
            echo=.75 if name.startswith('Ruins') or name=='Grove' else 0
            note(b+at,deg+(7 if lead=='bell' else 0),dur,.29 if lead=='reed' else .208,
                 lead,2.4 if lead=='bell' else .68,echo)
            if boss and j==0: note(b+at,deg-7,dur,.17,'reed',1)
    wavefile(name,buf,min(.74,.137*np.max(abs(np.tanh(buf)))/np.std(np.tanh(buf))))

if __name__ == '__main__':
    import runpy
    runpy.run_path(str(Path(__file__).with_name('chip_effects.py')))
