import matplotlib; matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.patches import FancyBboxPatch, FancyArrowPatch
plt.rcParams['font.family']='DejaVu Serif'
W,H=6.7,4.6
fig=plt.figure(figsize=(W,H)); ax=fig.add_axes([0,0,1,1]); ax.set_xlim(0,W); ax.set_ylim(H,0); ax.axis('off')
ec='#C9752A'; fc='#FCF1E2'; dark='#5A3A1A'
T=[("Experiential Learning Theory","(Rossetti, 2023)","Learning by doing: repeated,\nrisk-free cooking practice"),
   ("Game-Based Learning","(Arztmann et al., 2023)","Learning built into the\ngame mechanics"),
   ("Technology Acceptance Model","(Granić, 2022)","Perceived usefulness and\nease of use"),
   ("ISO/IEC 25010 Quality Model","(ISO, 2023)","Software quality\nevaluation")]
bw,bh=3.15,1.12
W,H=6.7,4.0
fig=plt.figure(figsize=(W,H)); ax=fig.add_axes([0,0,1,1]); ax.set_xlim(0,W); ax.set_ylim(H,0); ax.axis('off')
mx,my,mw,mh=0.85,1.48,W-1.7,1.04
pos=[(0.12,0.04),(W-0.12-bw,0.04),(0.12,my+mh+0.3),(W-0.12-bw,my+mh+0.3)]
for (x,y),(t,c,d) in zip(pos,T):
    ax.add_patch(FancyBboxPatch((x,y),bw,bh,boxstyle="round,pad=0,rounding_size=0.1",fc=fc,ec=ec,lw=2))
    ax.text(x+bw/2,y+0.22,t,ha='center',va='center',fontsize=11.5,fontweight='bold',color=dark)
    ax.text(x+bw/2,y+0.45,c,ha='center',va='center',fontsize=10.5,color=dark)
    ax.text(x+bw/2,y+0.8,d,ha='center',va='center',fontsize=10.5,color='#333',linespacing=1.15)
ax.add_patch(FancyBboxPatch((mx,my),mw,mh,boxstyle="round,pad=0,rounding_size=0.12",fc='#F8E1C0',ec=dark,lw=2.4))
ax.text(W/2,my+0.3,'SavorPinoy',ha='center',va='center',fontsize=17,fontweight='bold',color=dark)
ax.text(W/2,my+0.72,'A 2D Interactive Culinary Simulator for Preserving\nCALABARZON Traditional Food Heritage',ha='center',va='center',fontsize=10.5,color=dark,linespacing=1.15)
for (x,y) in pos:
    cx=x+bw/2
    if y<1: a,b=(cx,y+bh),(cx,my)
    else: a,b=(cx,y),(cx,my+mh)
    ax.add_patch(FancyArrowPatch(a,b,arrowstyle='-|>',mutation_scale=18,lw=2,color=dark,shrinkA=1,shrinkB=1))
fig.savefig('Figure01_TheoreticalFramework.png',dpi=300)
