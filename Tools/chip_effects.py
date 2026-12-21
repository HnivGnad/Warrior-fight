"""Render original one-shots with deterministic transients and pitched tails."""
import numpy as np
from pathlib import Path
import wave

SR = 22050
OUT = Path(__file__).resolve().parents[1]/'Assets/Resources/Chip'
rng = np.random.default_rng(910)
buf = np.zeros(SR*3)

def layer(at, dur, amp, start, end, kind='sine', decay=3, attack=.002):
    t = np.arange(round(SR*dur))/SR
    u = t/dur
    if kind == 'air':
        # Broad filtered noise, sweeping from one spectral band into another.
        hz = np.fft.rfftfreq(len(t),1/SR)
        spec = np.fft.rfft(rng.normal(size=len(t)))
        def band(f):
            x = np.fft.irfft(spec*(hz/f)*np.exp(-.5*(hz/f)**2),n=len(t))
            return x/(3*x.std())
        x = band(start)*(1-u)+band(end)*u
    else:
        phase = np.cumsum(start*(end/start)**u)/SR
        x = np.sin(2*np.pi*phase)
        if kind == 'chip': x = .65*x+.35*np.sign(x)
        if kind == 'tri': x = 1-4*abs(phase%1-.5)
        if kind == 'growl': x = np.sin(6.28*phase+2*np.sin(6.28*.61*phase))*(.7+.3*np.sin(95*t))
    i = round(at*SR)
    buf[i:i+len(t)] += amp*x*np.minimum(1,t/attack)*np.exp(-decay*u)*np.minimum(1,(dur-t)/.015)

def air(at,dur,amp,f,g,attack=.002):
    layer(at,dur,amp,f,g,'air',3,attack)

def thud(at,f=150,amp=.8,d=.18):
    layer(at,d,amp,f,f*.24,'tri',4)
    air(at,.05,amp*.7,1700,400)

def ring(at,f,d=.32,amp=.4):
    for m,a in ((1,1),(1.51,.51),(2.37,.38),(3.87,.23)):
        layer(at,d,amp*a,f*m,f*m*.993,'sine',5)

def drops(at,n,f):
    for j in range(n):
        h = rng.uniform(.6,1.6)*f
        layer(at+j*.032,.09,.39,h,h*2.3,'sine',2,.014)

def snap(at,f):
    air(at,.064,1.2,3300,800)
    layer(at,.085,.63,f,f*.55,'tri',5)

def save(name):
    i = np.flatnonzero(abs(buf)>1e-5)[-1]+1
    x = np.tanh(buf[:i])
    x *= min(.83/max(abs(x)), .21/np.sqrt(np.mean(x*x)))
    with wave.open(str(OUT/(name+'.wav')),'wb') as w:
        w.setparams((1,2,SR,0,'NONE',''))
        w.writeframes(np.rint(x*32767).astype('<i2').tobytes())
    buf.fill(0)

# Sword edges, different travel times and direction. Contact has its own cue.
for name,d,f,g in [('Slash',.18,4200,650),('Backhand',.135,800,5200),('Cleave',.29,1700,275)]:
    air(0,d,1.8,f,g,d*.17)
    layer(.01,d,.31,f*.18,g*.18,'tri',3,.02)
    if name=='Cleave': layer(.02,.27,.34,174,48,'growl')
    else: ring(.025,1520 if name=='Slash' else 2070,.12,.105)
    save(name)
thud(0,183); air(.02,.38,1,500,160); snap(.047,321); save('Boom')
snap(0,273); thud(.008,119); save('Hit')
snap(0,447); snap(.047,633); save('Bone')
thud(0,193); layer(.01,.26,.52,265,76,'growl'); save('Hurt')
air(0,.11,.8,4300,2200); ring(.012,536,.15); save('Block')
air(0,.123,1.1,1100,3200,.018); layer(.015,.128,.23,299,435,'tri'); save('Ready')
thud(0,160); ring(0,388,.4,.53); air(0,.075,.9,5350,800); save('Guard')
ring(0,1180,.59,.55); ring(.048,1770,.44); air(0,.1,1,6500,2500); save('Parry')
for j in range(6): snap(j**1.35*.033,710-j*88)
air(.068,.42,1.2,2300,520); save('Break')

# Cloth, scuff, secondary air impulse.
for name,f in [('Step',195),('StepAlt',141),('Land',93)]:
    thud(.004,f,.66,.12 if f>100 else .24)
    air(0,.15,.95,1130,2450)
    air(.028 if f>100 else .062,.095,.59,3500,1400)
    if f<100: air(0,.24,1.4,460,200)
    save(name)
air(0,.17,.85,500,1800); layer(.005,.135,.32,155,410,'tri'); save('Jump')
air(0,.23,1.35,3900,1050); layer(.016,.155,.34,367,872,'tri')
layer(.065,.18,.23,554,1240); save('Air')
air(0,.275,2.1,620,140,.026); air(.026,.17,.68,3100,600,.02)
layer(0,.142,.36,223,42); save('Dash')

# Blood charge, tearing wave and a brief upward siphon.
layer(0,.212,.45,96,431,'growl',.7,.08); air(0,.21,.8,550,2500,.09); save('Cast')
air(0,.39,1.55,3900,310,.032); layer(.016,.36,.57,338,48,'growl',2)
for j in range(4): layer(.045*j,.15,.21,920-j*145,143,'chip')
save('Blood')
layer(0,.17,.35,392,784); layer(.084,.24,.28,784,1175); save('Heal')
for j in range(5):
    thud(.075*j,98+j*11,.6)
    snap(.075*j+.023,312+j*119)
air(.025,.58,1.1,1000,4400,.16); layer(0,.46,.38,54,126,'growl',1); save('Thorn')
for j in range(5): ring(.008*j*j+.014*j,870+(j%3)*305,.145)
air(.025,.29,.7,1700,420); thud(.24,94); save('Chain')
for j in range(8): ring(.052*j-.002*j*j,471+83*j,.09,.34)
air(0,.41,1.35,270,1870,.21); save('Reel')
air(0,.46,1.9,920,4350); drops(.044,8,397); save('Splash')

# Enemy silhouettes and projectiles.
layer(0,.17,.6,540,115,'tri',5); air(.018,.23,.9,4000,1220,.027); save('Arrow')
snap(0,371); layer(.009,.095,.36,183,137); save('ArrowStick')
drops(0,3,283); save('Bubble')
layer(0,.2,.65,114,461,'tri',2,.022); drops(.047,4,163); save('Slime')
layer(0,.41,.62,118,61,'growl',1,.06); air(0,.43,.9,523,190,.062); save('Growl')
layer(0,.15,.62,216,73,'growl'); snap(.057,481); save('Bite')
snap(0,674); snap(.077,331); ring(.078,788,.105); save('Pinch')
air(0,.2,1.3,1350,5950,.04); ring(.055,1341,.16); save('Thrust')
for j in range(3): air(.071*j,.2,1.38,3200,630,.016)
layer(0,.28,.48,274,61,'growl'); save('Claws')
for j in range(8): snap(.041*j,451-39*j)
thud(0,106,.92,.41); air(.05,.51,1.55,550,232); save('Bark')
air(0,.62,2.1,390,2200,.044); layer(0,.45,.55,145,39,'growl')
for j in range(12): air(.04*j,.042,.8,4800,1400)
save('Fire')
air(0,.73,2.3,540,2950,.075); thud(.064,96,.87,.46); drops(.155,12,244); save('Breaker')
for j in range(4): air(j*.15,.3,1.3,430,2150,.1)
layer(0,.84,.32,64,226,'tri',.65,.16); drops(.22,13,135); save('Vortex')
for j in range(3): layer(j*.098,.67,.22,174*(j+1),349*(j+1),'sine',1,.2)
save('Spirit')
thud(0,109,.65,.14); thud(.162,83,.49,.19); save('Beat')

# Short UI earcons and cadences.
for name,notes,step,kind in [
    ('Tick',[83],.047,'tri'),('Select',[72,79],.067,'chip'),
    ('Back',[67,60],.08,'tri'),('Deny',[43,42],.093,'chip'),
    ('Warn',[70,70],.092,'tri'),('Save',[60,67,76],.115,'sine'),
    ('Book',[76,79,83,86,91],.081,'sine'),('Chest',[55,62,67,71],.098,'tri'),
    ('Revive',[50,57,62,65,69,74],.125,'sine'),
    ('Death',[55,53,50,49,38],.214,'tri'),('Win',[62,66,69,74,69,78],.144,'chip')]:
    if name=='Book': air(0,.24,.63,3300,1850)
    if name=='Chest': snap(0,243)
    if name=='Death': thud(0,124,.8,.55)
    for j,m in enumerate(notes):
        f = 440*2**((m-69)/12)
        layer(step*j,step*(1.34 if len(notes)<3 else 3.55),.43,f,f,kind)
    save(name)

# Solar Eclipse: rising partials, healing chime, release and the expanding impact.
rng = np.random.default_rng(7521)
for j, f in enumerate((73.42, 110, 146.83, 220, 293.66)):
    layer(j*.18, 1.5-j*.18, .21, f*.67, f, 'tri', .18, .32)
for j in range(12):
    at = 1.38*(1-(1-j/12)**1.65)
    f = 294*2**([0, 7, 12, 14, 19, 24][j%6]/12)
    layer(at,.116,.18,f*.82,f,'chip',2,.012)
air(0,1.5,.82,210,2900,1.1)
save('SolarCharge')

for j,f in enumerate((587,880,1175,1479)):
    layer(j*.063,.58,.31,f,f*1.003,'sine',4,.006)
ring(0,587,.48,.12)
save('SolarReady')

thud(0,184,.91,.31)
layer(.01,.47,.47,520,64,'growl',2,.012)
layer(.045,.34,.26,950,140,'chip',2,.02)
air(0,.65,1.75,2770,290,.04)
save('SolarFire')

thud(0,137,.94,.52)
air(0,.84,1.65,1260,100,.012)
for j in range(9):
    air(.05+j*.045,.095,.65,4270,760,.005)
ring(.016,440,.51,.18)
layer(.07,.74,.4,94,38,'growl',3)
save('SolarBurst')

# Three motes converge, followed by a bright open chord.
for j, hz in enumerate((392, 493.88, 587.33)):
    layer(.14*j,.36,.32,hz,hz,'chip',4,.008)
    layer(.14*j,.49,.18,hz*2,hz*2,'sine',4)
layer(0,.46,.17,180,780,'tri',.65,.24)
for j,hz in enumerate((196,392,587.33,784,987.77,1174.66)):
    layer(.46+.023*j,1.56,.26,hz,hz,'tri',4,.018)
ring(.46,784,1.38,.34)
ring(.74,1568,.92,.13)
save('SolarUnlock')

# Total eclipse: converging shards, falling sun lance and delayed ground rupture.
rng = np.random.default_rng(3246)
for i,f in enumerate((330,494,659)):
    ring(.22*i,f,.75,.29)
    layer(.22*i,.98-.22*i,.13,f/2,880,'tri',.55,.13)
air(.15,.98,.42,220,3500,.73)
thud(1.06,149,.72,.56)
for f in (220,330,440,659,988):
    layer(1.06,1.75,.21,f,f,'tri',3,.018)
ring(1.11,1320,1.58,.27)
save('ZenithAwaken')

layer(0,.14,.55,1930,125,'chip',3)
air(.01,.27,1.18,3950,740)
thud(.018,282,.62,.26)
ring(.035,854,.46,.26)
save('ZenithRay')

thud(0,128,1.12,.75)
layer(.01,1.04,.63,106,34,'growl',3)
air(0,.9,1.35,1550,90)
for i in range(14):
    air(.035*i,.084,.42,3480,650)
ring(.08,329,1.2,.35)
ring(.2,658,1.3,.14)
save('ZenithBlast')
