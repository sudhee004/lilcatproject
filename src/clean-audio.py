"""Prepare the embedded cat clips offline. Requires numpy and FFmpeg."""
from pathlib import Path
import wave, subprocess
import numpy as np

root = Path(__file__).resolve().parent
rate = 24000
def read(name):
    raw = subprocess.check_output(['ffmpeg','-loglevel','error','-nostdin','-i',str(root/(name+'.ogg')),
            '-ar',str(rate),'-ac','1','-f','f32le','-'])
    return np.frombuffer(raw, '<f4').astype(float)
def time(x):
    return np.arange(len(x)) / rate
def soft(x):
    return .5 - .5*np.cos(np.pi*np.clip(x,0,1))
def fade(x,start,end):
    t=time(x)
    return x*soft(t/start)*soft((t[-1]-t)/end)
def band(x,lo,hi):
    f=np.fft.rfftfreq(len(x),1/rate)
    return np.linalg.norm(np.fft.rfft(x)[(f>=lo)&(f<hi)])*np.sqrt(2)/len(x)
def db(x):
    return round(20*np.log10(max(1e-9,x)),1)
def write(name,x):
    assert not np.isnan(x).any() and max(abs(x))<.7
    with wave.open(str(root/(name+'.wav')),'wb') as out:
        out.setparams((1,2,rate,0,'NONE','not compressed'))
        out.writeframes((x*32767).round().astype('<i2').tobytes())
    print(name,'peak',db(max(abs(x))),'rms',db(np.std(x)),'low (<400Hz)',db(band(x,1,400)),'voice (500-4500Hz)',db(band(x,500,4500)))
def clean_meow(x):
    # Smooth, overlapping harmonic mask follows the pitch of this specific meow.
    # The persistent 70 and 140 Hz rumble is below the entire call.
    n=1024
    shift=n//8
    w=np.hanning(n)
    a=np.pad(x,(n,n))
    out=np.zeros_like(a)
    f=np.fft.rfftfreq(n,1/rate)
    anchors=[0,.068,.10,.14,.18,.22,.27,.33,.39,.46,.52,.58,.64,.71,.77,.84,.93]
    pitch=[485,536,623,719,752,788,782,799,820,842,855,864,853,868,884,897,910]
    for i in range(0,len(a)-n,shift):
        t=(i-n*.5)/rate
        if t<.02 or t>.93: continue
        freq=np.interp(t,anchors,pitch)
        h=np.maximum(1,np.rint(f/freq))
        width=41+12*h+28*(t<.15)
        k=(f-h*freq)/width
        mask=np.exp(-.5*k**2)*soft((f-422)/130)*soft((6800-f)/1800)
        z=np.fft.rfft(w*a[i:i+n])
        mask*=.35+.65*soft(abs(z)/1.1)
        out[i:i+n]+=np.fft.irfft(z*mask)*w
    y=out[n:n+len(x)]/3
    return fade(y[int(.045*rate):int(.88*rate)],.06,.15)
def retime(x,a,b):
    n=int(len(x)/((a+b)/2))
    g=np.linspace(0,1,n)
    return np.interp((a*g+(b-a)*g*g/2)*n,np.arange(len(x)),x)

orig=read('meow')
print('Original rumble vs voice',db(band(orig,1,400)/band(orig,500,4500)),'dB')
clean=clean_meow(orig)
print('Clean rumble vs voice',db(band(clean,1,400)/band(clean,500,4500)),'dB')
# Slight natural variation in pitch. The shorter greeting fades smoothly.
meow=fade(retime(clean,1.05,.79),.027,.1)
write('meow',meow*.176/max(abs(meow)))
mew=fade(retime(clean[:int(rate*.65)],1.14,1.02),.03,.17)
write('mew',mew*.126/max(abs(mew)))
# A separate pass for the low purring sound. Keep the 27 Hz pulses and
# their harmonics, soften the breath noise, and level individual breaths.
x=read('purr')[int(.47*rate):int(3.55*rate)]
f=np.fft.rfftfreq(len(x),1/rate)
z=np.fft.rfft(x)
filt=soft((f-16)/17)*(1/(1+(f/675)**4))**.8
y=np.fft.irfft(z*filt,n=len(x))
rad=int(.084*rate)
sum2=np.cumsum(np.pad(y*y,(rad,rad),mode='reflect'))
env=np.sqrt(np.maximum(0,(sum2[rad*2:]-sum2[:-rad*2])/(2*rad)))
y=y*np.clip(.026/(env+.005),.38,2.45)**.84
y=fade(.145*np.tanh(y/.145),.23,.33)
write('purr',y)
