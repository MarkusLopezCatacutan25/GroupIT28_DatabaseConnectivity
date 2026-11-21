import matplotlib; matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.patches import FancyBboxPatch, FancyArrowPatch
plt.rcParams['font.family']='DejaVu Sans'
W=6.7
layers=[
 ("Users", "#555555","#F4F4F4", [("Student / Player","JHS TLE and 1st-year\nCIHM learners"),("Instructor / Admin","TLE and culinary\ninstructors (read-only)")]),
 ("Presentation Layer (Views)","#1F5C99","#E8F1FB",[("Main Menu","Play · Cards · Settings"),("Guest Sign-in","nickname"),("Tutorial","7 animated parts"),("Map and Trivia","province · question"),
   ("Kitchen","prep · stove · sandok"),("Results","score · stars · Top 10"),("Heritage Cards","collection, n of 4"),("Admin Dashboard","statistics · players")]),
 ("Game Logic Layer (Controllers)","#2E7D32","#EAF5EA",[("Game Session","random province\nand dish · retry"),("Trivia Manager","2 questions per dish\nbonus if correct"),("Preparation","wash · peel · cut\nfood safety"),("Cooking FSM","ingredient order\nheat · stir · serve"),
   ("Scoring","cutting · sequence\nthermal · stars"),("Heritage Cards","unlock after a\nverified save"),("Audio Manager","music · sound\neffects · volume"),("Admin Controller","sign-in check\nsign-out")]),
 ("Data Layer (Models and Services)","#A8640F","#FCF1E2",[("Recipe Content","4 dishes · steps\ntrivia questions"),("Attempt Save","write → read-back\nverify"),("Attempt Query","history · Top 10"),("Local Storage","settings · cards\npending saves"),("Admin Query","read-only\nplayer data")]),
 ("Cloud Services (Firebase)","#5E3A99","#F1EAFA",[("Firebase Authentication","anonymous (players)\nemail/password (admins)"),("Realtime Database","attempts · leaderboard\nadmins · security rules")]),
]
arrows=["touch / click input","commands  ↓     ↑  updated state","save / read  ↓     ↑  verified / failed","Firebase SDK over HTTPS"]
vgap=0.08; hdr=0.28; pad=0.07; lgap=0.27
def BH(L): return 0.48 if L[0].startswith("Presentation") else 0.62
# compute height
def rows(n,c): return (n+c-1)//c
def cols(L): n=len(L[3]); return 2 if n==2 else (5 if n==5 else 4)
H=sum(hdr+rows(len(L[3]),cols(L))*(BH(L)+vgap)+pad for L in layers)+lgap*(len(layers)-1)+0.05
fig=plt.figure(figsize=(W,H)); ax=fig.add_axes([0,0,1,1]); ax.set_xlim(0,W); ax.set_ylim(H,0); ax.axis('off')
y=0.02; mids=[]
for i,(name,ec,fc,boxes) in enumerate(layers):
    L=(name,ec,fc,boxes); bh=BH(L); c=cols(L); r=rows(len(boxes),c)
    lh=hdr+r*(bh+vgap)+pad
    ax.add_patch(FancyBboxPatch((0.03,y),W-0.06,lh,boxstyle="round,pad=0,rounding_size=0.08",fc=fc,ec=ec,lw=1.4))
    ax.text(0.15,y+0.17,name,fontsize=11.5,fontweight='bold',color=ec,va='center')
    inner=W-0.06-0.24; g=0.08 if c==5 else 0.1; bw=(inner-(c-1)*g)/c
    for k,(t,d) in enumerate(boxes):
        rr,cc=divmod(k,c)
        nrow=min(c,len(boxes)-rr*c); off=(c-nrow)*(bw+g)/2
        x=0.15+off+cc*(bw+g); by=y+hdr+rr*(bh+vgap)
        ax.add_patch(FancyBboxPatch((x,by),bw,bh,boxstyle="round,pad=0,rounding_size=0.06",fc='white',ec=ec,lw=1.1))
        ax.text(x+bw/2,by+(0.16 if bh>0.5 else 0.15),t,fontsize=10,fontweight='bold',ha='center',va='center',color='#111')
        ax.text(x+bw/2,by+(0.42 if bh>0.5 else 0.34),d,fontsize=9,ha='center',va='center',color='#333',linespacing=1.15)
    mids.append((y,y+lh)); y+=lh+lgap
for i,lab in enumerate(arrows):
    y0=mids[i][1]; y1=mids[i+1][0]
    if i in (1,2):
        ax.add_patch(FancyArrowPatch((W/2-0.9,y0),(W/2-0.9,y1),arrowstyle='-|>',mutation_scale=12,lw=1.4,color='#333'))
        ax.add_patch(FancyArrowPatch((W/2+0.9,y1),(W/2+0.9,y0),arrowstyle='-|>',mutation_scale=12,lw=1.4,color='#333',linestyle='--'))
        l,rr=lab.split('  ↓     ↑  ')
        ax.text(W/2-0.8,(y0+y1)/2,l,fontsize=9.5,va='center',ha='left')
        ax.text(W/2+1.0,(y0+y1)/2,rr,fontsize=9.5,va='center',ha='left')
    else:
        st='<|-|>' if i==3 else '-|>'
        ax.add_patch(FancyArrowPatch((W/2,y0),(W/2,y1),arrowstyle=st,mutation_scale=12,lw=1.4,color='#333'))
        ax.text(W/2+0.1,(y0+y1)/2,lab,fontsize=9.5,va='center')
print('H',H)
fig.savefig('Figure09_SystemArchitecture.png',dpi=300)
