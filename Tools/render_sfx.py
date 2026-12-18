"""Original M12-A.1 sound bank. Run with Python 3 and NumPy 2."""
import base64
import io
import wave
from pathlib import Path
import numpy as np

root = Path(__file__).resolve().parents[1]
bank = root / 'Assets/_Project/Audio/Resources/Audio/Sfx'
bank.mkdir(exist_ok=True)
rate = 24000
rng = np.random.default_rng(3527)
tau = 2*np.pi
sounds = {}


def time(d):
    return np.arange(round(rate*d))/rate


def air(t, center, width):
    # Band-limited turbulence using random spectral phase
    freq = np.fft.rfftfreq(len(t), 1/rate)
    spec = np.exp(-.5*((freq-center)/width)**2 + 1j*rng.uniform(0, tau, len(freq)))
    spec[freq < 45] = 0
    y = np.fft.irfft(spec, n=len(t))
    return y/y.std()


def add(start, y):
    i = round(start*rate)
    mix[i:i+len(y)] += y[:len(mix)-i]


def ring(start, f, d, gain, modes=(1, 2.68, 4.5)):
    t = time(d)
    add(start, gain*sum(np.sin(tau*f*m*t)*np.exp(-(5+j)*t/d)/(1+j)
                        for j, m in enumerate(modes) if f*m < 7000))


def wind(start, d, f, width, gain):
    t = time(d)
    add(start, gain*air(t, f, width)*np.sin(np.pi*t/d)**1.8)


def string(start, f, d, gain):
    # Plucked delay line with frequency-dependent damping
    n = round(rate/f)
    y = np.zeros(len(time(d)))
    y[:n] = rng.normal(size=n)
    y[:n] -= y[:n].mean()
    for i in range(n, len(y)):
        y[i] = .978*(.55*y[i-n]+.45*y[i-n+1])
    add(start, gain*y*np.exp(-3*time(d)/d))


def voice(start, d, f, vowel, gain):
    t = time(d)
    u = t/d
    phase = tau*np.cumsum(f*(1.1+.22*np.sin(5*u)-.4*u+.046*np.sin(158*t)))/rate
    throat = sum(np.sin(k*phase)*(.16/k + np.exp(-((k*f-vowel)/180)**2)
                 + .35*np.exp(-((k*f-2.5*vowel)/240)**2)) for k in range(1, 26))
    add(start, gain*np.sin(np.pi*u)**.75*(throat*(.8+.2*np.sin(191*t))+air(t, 480, 310)*.24))


def horn(start, note, d, gain):
    t = time(d)
    p = tau*440*2**((note-69)/12)*(t-.00052*(1-np.exp(-70*t)))+.13*np.sin(31*t)
    env = np.minimum(1, t/.044)*np.minimum(1, (d-t)/.14)
    add(start, gain*env*sum(np.sin(k*p)*env**(.35*k)/k**1.25 for k in range(1, 8)))


def rubble(start, n, span, f):
    for i in range(n):
        x = start+span*rng.random()
        ring(x, rng.uniform(.65, 1.45)*f, .095, rng.uniform(.12, .45))
        wind(x, .034, f, f*.6, .14)


def blast(start, f, gain):
    t = time(.59)
    add(start, gain*np.minimum(t*400, 1)*np.exp(-8*t)*(
        air(t, f, f*.6)+.45*air(t, 650, 510)*np.exp(-29*t)
        +np.sin(tau*(f*.65*t+1.1*(1-np.exp(-74*t))))))


def begin(d):
    global mix
    mix = np.zeros(len(time(d)))


def save(name, target=.105):
    y = mix-mix.mean()
    if name == 'Inferno':
        # Crossfade the continuation onto the loop head
        n = rate//5
        w = np.linspace(0, np.pi/2, n)
        y[:n] = y[:n]*np.sin(w)+y[-n:]*np.cos(w)
        y = y[:-n]
    else:
        y[:24] *= np.linspace(0, 1, 24)
        y[-240:] *= np.linspace(1, 0, 240)
    y = np.tanh(y*target/np.sqrt(np.mean(y*y)))
    y *= min(1, .46/max(abs(y)))
    sounds[name] = y


begin(.09)
ring(0, 860, .062, 1)
ring(.023, 540, .055, .41)
save('Ui', .055)
begin(.13)
for x, f in [(0, 480), (.038, 1520), (.055, 930)]:
    ring(x, f, .075, .7, (1, 1.71, 2.38))
save('Select', .06)
begin(.28)
wind(0, .21, 960, 430, 1)
wind(.08, .2, 470, 190, .8)
save('Navigate', .057)
begin(.39)
wind(0, .15, 420, 310, .19)
ring(.09, 165, .28, 1)
ring(.13, 264, .2, .64)
rubble(.14, 8, .15, 750)
save('Build')
begin(.32)
horn(0, 62, .16, 1)
horn(.11, 57, .21, .8)
save('Invalid', .065)
begin(.62)
for i, f in enumerate([784, 988, 1175, 1568]):
    ring(.067*i, f, .41, 1, (1, 2.01, 3.1))
save('Upgrade', .078)
begin(.4)
for x, f in [(0, 1510), (.079, 1810), (.132, 1730), (.164, 1820)]:
    ring(x, f, .22, .9-x*3, (1, 1.38, 2.16))
save('Sell', .065)
begin(.23)
string(0, 325, .16, .95)
wind(.012, .14, 2350, 750, .15)
wind(.044, .18, 1100, 480, .21)
save('Archer', .082)
begin(.35)
ring(0, 280, .12, .6)
ring(.04, 625, .11, .4)
string(.051, 117, .27, 1)
wind(.09, .24, 580, 290, .28)
save('Ballista')
begin(.64)
blast(0, 102, 1)
blast(.118, 145, .24)
save('Cannon', .135)
begin(.33)
ring(0, 202, .24, .8)
wind(.01, .19, 390, 195, .5)
wind(.07, .26, 2650, 870, .095)
save('Bomb')
begin(.69)
blast(0, 170, .95)
blast(.055, 85, .94)
rubble(.13, 23, .44, 820)
save('Explosion', .135)
begin(.12)
wind(0, .055, 850, 540, .42)
ring(.009, 358, .106, 1)
save('Impact', .072)
begin(.44)
wind(0, .4, 1500, 710, .23)
for i in range(9):
    ring(i*.023, rng.choice([1175, 1568, 1760, 2349]), .22, .41, (1, 1.994))
save('Frost', .075)
begin(.19)
for x in [0, .012, .04, .061, .12]:
    t = time(.048)
    add(x, np.exp(-86*t)*(.45*air(t, 2150, 1120)+np.sin(tau*(1660*t-15600*t*t))))
save('Tesla', .08)
begin(2.2)
t = time(2.2)
mix += air(t, 245, 148)*(.6+.19*np.sin(13*t)+.13*np.sin(29*t))
mix += air(t, 965, 490)*.15+.19*np.sin(tau*147*t+.6*np.sin(15*t))
for x in rng.uniform(0, 2.1, 39):
    wind(x, .018, 2070, 790, .25)
save('Inferno', .071)

for name, d, f, vowel in [('Goblin', .26, 262, 1080), ('Orc', .39, 112, 600),
                           ('Troll', .54, 78, 390), ('BossDeath', .91, 66, 470)]:
    begin(d+.07)
    voice(.034, d, f, vowel, .55)
    if name == 'Orc':
        ring(0, 330, .29, 1.7, (1, 1.43, 3.52))
    if name == 'BossDeath':
        blast(0, 110, 1)
        rubble(.42, 16, .4, 410)
    save(name, .125 if name == 'BossDeath' else .085)
begin(.41)
for i, x in enumerate([0, .042, .115, .16, .19, .27, .296]):
    ring(x, rng.uniform(550, 1320), .106, 1-i*.12, (1, 2.87))
save('Skeleton', .078)
begin(.65)
rubble(0, 9, .087, 1100)
rubble(.09, 32, .43, 250)
wind(.04, .55, 151, 92, .31)
save('Golem')
begin(.6)
for i in range(5):
    ring(i*.057, 988*2**(-i/5), .32, .65, (1, 1.5, 2))
mix[:] = mix[::-1].copy()
wind(.09, .5, 760, 360, .22)
mix *= np.minimum(1, (.6-time(.6))/.16)
save('Shaman', .08)
begin(.53)
ring(.009, 107, .51, 1)
ring(.024, 192, .29, .83)
rubble(.045, 15, .35, 510)
save('Castle', .13)
for name, notes, step in [('Wave',[55,62],.19), ('BossSpawn',[38,33],.39),
                          ('BossEnraged',[40,43,46],.18), ('BossBerserk',[43,46,49,55],.14),
                          ('Victory',[62,66,69,74],.215), ('Defeat',[57,53,50,45],.35),
                          ('CampaignComplete',[62,69,74,73,74,78,81],.2)]:
    begin(step*len(notes)+.58)
    for i, note in enumerate(notes):
        d = step+(.57 if i==len(notes)-1 else .074)
        horn(i*step, note, d, 1)
        horn(i*step, note-12, d, .65)
        if name.startswith('Boss'):
            horn(i*step, note+7, d, .57)
        if name=='CampaignComplete':
            ring(i*step, 880*2**((note-69)/12), .46, .63)
    save(name, .13 if name!='Wave' else .09)


def wav(y, hz):
    buf = io.BytesIO()
    with wave.open(buf, 'wb') as out:
        out.setparams((1, 2, hz, 0, 'NONE', 'PCM'))
        out.writeframes((y*32767).astype('<i2').tobytes())
    return buf.getvalue()


def original(name):
    order = ('Archer Cannon Bomb Frost Tesla Ballista Inferno Impact Explosion Freeze Build '
             'Upgrade Sell Invalid Ui Wave Castle EnemyDeath BossSpawn BossEnraged BossBerserk '
             'Victory Defeat CampaignComplete BossDeath').split()
    if name in ('Navigate','Select'):
        name = 'Ui'
    if name not in order:
        name = 'EnemyDeath'
    if name=='Frost':
        name = 'Freeze'
    d = {'Cannon':.55,'Explosion':.55,'Inferno':.48,'Victory':1.4,'CampaignComplete':1.4}.get(name,.22)
    t = np.arange(int(np.ceil(d*22050)))/22050
    seed = order.index(name)*7919+31
    noise = []
    for _ in t:
        seed = (seed*1664525+1013904223)&0xffffffff
        noise.append(((seed>>8)&65535)/32768-1)
    p = tau*t*{'Cannon':85,'Explosion':85,'Tesla':460,'Archer':240,'Ballista':240}.get(name,330)
    return (.16*(np.sin(p)+.3*np.sin(2.01*p))+.12*np.array(noise))*(1-np.arange(len(t))/len(t))**(2 if name=='Cannon' else 3)


# Keep the exact A.1 renders for review and isolate the new random sequence.
previous = {key: wav(sounds[key], rate) for key in ('Ballista', 'Frost')}
rng = np.random.default_rng(1202)


def soften(name, cutoff):
    y = sounds[name]
    freq = np.fft.rfftfreq(len(y), 1/rate)
    y = np.fft.irfft(np.fft.rfft(y) / (1 + (freq/cutoff)**6), n=len(y))
    y[:72] *= np.linspace(0, 1, 72)
    y[-360:] *= np.linspace(1, 0, 360)
    gain = .078/np.sqrt(np.mean(y*y)) if name == 'Ballista' else 1
    sounds[name] = y * min(gain, .38/max(abs(y)))


begin(.35)
# Short wood strain, two staggered string courses and the bolt's air wake.
wind(0, .067, 285, 98, .23)
wind(.027, .038, 530, 150, .19)
string(.047, 92, .27, .94)
string(.052, 138, .20, .55)
wind(.048, .028, 1120, 410, .24)
wind(.068, .19, 680, 250, .23)
wind(.116, .227, 295, 120, .29)
save('Ballista', .104)
soften('Ballista', 1630)

begin(.44)
wind(0, .36, 660, 335, .24)
wind(.025, .405, 307, 64, .135)
# Soft attacks, detuned pairs and overlapping decays diffuse the crystal peaks.
for i, f in enumerate([784, 587, 988, 659, 880, 523, 740]):
    t = time(.215)
    env = (1-np.exp(-t/.019))**2 * np.exp(-19*t)
    p = tau*f*t
    add(.012+i*.031, .34*env*(np.sin(p)+.58*np.sin(1.009*p)+.18*np.sin(1.84*p)))
save('Frost', .068)
soften('Frost', 1800)

html = """<!doctype html><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1">
<title>Medieval Defense | Sound review</title><style>
body{background:#142029;color:#fff4db;font:16px system-ui;margin:5% auto;width:min(94%,840px)}
h1,h2{color:#edc585;font-family:Georgia}section{display:flex;align-items:center;gap:12px;flex-wrap:wrap;border-top:1px solid #48606a;padding:10px}
strong{width:160px}audio{vertical-align:middle;width:210px;height:36px}label{font-size:14px}
</style><h1>Medieval Defense · Sound review</h1>
<p>Compare Ballista and Frost first. Other pairs compare M12-A with M12-A.1. These previews omit game mixing and pitch variation. Inferno loops until paused.</p>
<h2>M12-A.2 · Release and ice</h2>
<script>document.addEventListener('play',e=>document.querySelectorAll('audio').forEach(a=>{if(a!=e.target)a.pause()}),true)</script>"""
for name in [*previous, *(key for key in sounds if key not in previous)]:
    y = sounds[name]
    data = wav(y, rate)
    path = bank/(name+'.wav')
    if not path.exists() or path.read_bytes() != data:
        path.write_bytes(data)
    if name in ('Ui','Archer','Goblin','Castle'):
        html += '<h2>'+{'Ui':'Interface and building','Archer':'Weapons','Goblin':'Enemies','Castle':'Battle and results'}[name]+'</h2>'
    html += f'<section><strong>{name}</strong>'
    pairs = ([('M12-A.1', previous[name]), ('M12-A.2', data)] if name in previous
             else [('Old', wav(original(name), 22050)), ('New', data)])
    for title, buf in pairs:
        loop = ' loop' if name=='Inferno' and title=='New' else ''
        html += f'<label>{title} <audio aria-label="{name} {title}" controls{loop} src="data:audio/wav;base64,{base64.b64encode(buf).decode()}"></audio></label>'
    html += '</section>'
(root/'Docs/M12_Sound_Review.html').write_text(html, encoding='utf8')
print(len(sounds), sum(len(y)*2+44 for y in sounds.values()), max(max(abs(y)) for y in sounds.values()))
