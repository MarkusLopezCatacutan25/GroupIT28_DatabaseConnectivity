import matplotlib; matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.patches import Ellipse, FancyBboxPatch, FancyArrowPatch, Circle
plt.rcParams['font.family']='DejaVu Sans'
W,H=6.7,7.35
fig=plt.figure(figsize=(W,H)); ax=fig.add_axes([0,0,1,1]); ax.set_xlim(0,W); ax.set_ylim(H,0); ax.axis('off')
BL=('#1F5C99','#E8F1FB'); PU=('#5E3A99','#F1EAFA'); OR=('#A8640F','#FCF1E2')
def actor(x,y,name):
    k=dict(color='#222',lw=1.8)
    ax.add_patch(Circle((x,y-0.42),0.11,fill=False,**k))
    ax.plot([x,x],[y-0.31,y+0.05],**k); ax.plot([x-0.2,x+0.2],[y-0.2,y-0.2],**k)
    ax.plot([x,x-0.17],[y+0.05,y+0.33],**k); ax.plot([x,x+0.17],[y+0.05,y+0.33],**k)
    ax.text(x,y-0.78,name,ha='center',va='center',fontsize=10.5,fontweight='bold',linespacing=1.05)
def uc(x,y,t,c,w=2.1,h=0.44):
    ax.add_patch(Ellipse((x,y),w,h,fc=c[1],ec=c[0],lw=1.3,zorder=3))
    ax.text(x,y,t,ha='center',va='center',fontsize=10,zorder=4,linespacing=1.1)
    return (x,y,w,h)
# system boundary
ax.add_patch(FancyBboxPatch((1.0,0.05),4.45,H-0.1,boxstyle="round,pad=0,rounding_size=0.08",fc='none',ec='#1F5C99',lw=1.6))
ax.text(3.22,0.25,'SavorPinoy (Android / Windows)',ha='center',va='center',fontsize=11,fontweight='bold',color='#1F5C99')
cx=2.28; y0=0.75; st=0.5
player=["View tutorial / How to Play","Adjust settings","Answer province trivia","Prepare ingredients\n(wash, peel, cut)","Cook and serve dish","View results and stars","Save attempt","View history and Top 10","View Heritage Cards","Sign in as guest"]
P={}
for i,t in enumerate(player): P[t]=uc(cx,y0+i*st,t,BL,h=0.46 if '\n' in t else 0.42)
admin=["Sign in as admin","View dish statistics","View player list"]
A={}
for i,t in enumerate(admin): A[t]=uc(cx,y0+len(player)*st+0.25+i*st,t,PU)
R={}
R['unlock']=uc(4.48,P["Cook and serve dish"][1]+0.25,"Unlock\nHeritage Card",OR,w=1.55,h=0.55)
R['verify']=uc(4.48,P["View history and Top 10"][1]+0.25,"Verify save\n(read-back)",OR,w=1.55,h=0.55)
R['admin']=uc(4.48,A["Sign in as admin"][1]+0.25,"Check admin\naccess",OR,w=1.55,h=0.55)
# actors
pa=(0.5,P["Answer province trivia"][1]+1.2); aa=(0.5,A["View dish statistics"][1]-0.05)
actor(pa[0],pa[1]-0.05,"Student /\nPlayer"); actor(aa[0],aa[1]-0.05,"Instructor /\nAdmin")
def edge_pt(e,side):
    x,y,w,h=e; return (x-w/2 if side=='L' else x+w/2, y)
for t,e in P.items(): ax.plot([pa[0]+0.22,e[0]-e[2]/2],[pa[1]-0.2,e[1]],color='#444',lw=1.0,zorder=1)
for t,e in A.items(): ax.plot([aa[0]+0.22,e[0]-e[2]/2],[aa[1]-0.2,e[1]],color='#444',lw=1.0,zorder=1)
def dash(a,b,lab,lx,ly):
    ax.add_patch(FancyArrowPatch(a,b,arrowstyle='-|>',mutation_scale=11,lw=1.2,ls='--',color='#555',zorder=2))
    ax.text(lx,ly,lab,fontsize=9,ha='center',va='center',color='#333',bbox=dict(fc='white',ec='none',pad=0.5),zorder=5)
s=P["Save attempt"]
dash((R['unlock'][0]-0.45,R['unlock'][1]+0.24),(s[0]+0.8,s[1]-0.17),'«extend»\n(if verified)',3.95,(s[1]+R['unlock'][1])/2+0.1)
dash((s[0]+s[2]/2,s[1]),(R['verify'][0]-0.78,R['verify'][1]-0.02),'«include»',3.55,(s[1]+R['verify'][1])/2-0.2)
a=A["Sign in as admin"]
dash((a[0]+a[2]/2,a[1]),(R['admin'][0]-0.78,R['admin'][1]),'«include»',3.55,(a[1]+R['admin'][1])/2-0.22)
# Firebase
fb=(5.6,4.55,1.05,1.0)
ax.add_patch(FancyBboxPatch((fb[0],fb[1]),fb[2],fb[3],boxstyle="round,pad=0,rounding_size=0.05",fc=PU[1],ec=PU[0],lw=1.4))
ax.text(fb[0]+fb[2]/2,fb[1]+0.2,'«system»',ha='center',fontsize=9,va='center',color='#444')
ax.text(fb[0]+fb[2]/2,fb[1]+0.43,'Firebase',ha='center',fontsize=10.5,fontweight='bold',va='center')
ax.text(fb[0]+fb[2]/2,fb[1]+0.74,'Auth +\nDatabase',ha='center',fontsize=9,va='center',linespacing=1.1)
for e,dy in [(R['verify'],0.25),(R['admin'],0.8),(P["Sign in as guest"],0.55)]:
    ax.plot([e[0]+e[2]/2,fb[0]],[e[1],fb[1]+dy],color=PU[0],lw=1.1,zorder=1)
fig.savefig('Figure11_UseCaseDiagram.png',dpi=300)
