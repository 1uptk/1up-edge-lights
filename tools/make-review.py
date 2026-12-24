from reportlab.pdfgen.canvas import Canvas
from reportlab.pdfbase import pdfmetrics as pm
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.colors import HexColor
from reportlab.lib.utils import simpleSplit
import hashlib, pathlib, pypdf
for f,n in [('S','segoeui'),('B','segoeuib'),('M','consola')]:
 pm.registerFont(TTFont(f,'C:/Windows/Fonts/'+n+'.ttf'))
pathlib.Path('rebuilt').mkdir(exist_ok=True)
out='rebuilt/Technical-Review.pdf'
c=Canvas(out,pagesize=(612,792),pageCompression=1)
c.setTitle('1up Edge Lights | Accessibility and technical review')
c.setAuthor('1up TK')
ink='#12251F';text='#273D35';muted='#49635A';green='#126447';lime='#A4FA48';pale='#EEF6F0';rule='#CDDDD3';white='#FFFFFF'
def box(x,y,w,h,col):
 c.setFillColor(HexColor(col));c.rect(x,792-y-h,w,h,fill=1,stroke=0)
def label(x,y,s,z=11,f='S',col=text,right=False):
 c.setFillColor(HexColor(col));c.setFont(f,z)
 (c.drawRightString if right else c.drawString)(x,792-y,s)
def para(x,y,s,w=516,z=11.3,ld=16,col=text,f='S'):
 for line in simpleSplit(s,f,z,w):
  label(x,y,line,z,f,col);y+=ld
 return y
def page(i,title,tag):
 global num
 num=i
 c.bookmarkPage(str(i));c.addOutlineEntry(title,str(i))
 box(48,30,38,23,lime);label(54,46,'1up',13,'B',ink);label(96,46,'EDGE LIGHTS',11,'B',ink)
 label(564,46,'ADMINISTRATION REVIEW     /     '+tag,9,'B',green,True)
 box(48,65,516,1,rule)
 label(48,108,title,28,'B',ink)
def end():
 box(48,743,516,1,rule);label(48,764,'1up TK     /     Discord: TK.comp',9,'S',muted)
 label(564,764,'TECHNICAL REVIEW      '+str(num)+'  /  6',9,'B',muted,True)
 c.showPage()
def section(y,headline,body,x=48,w=516):
 label(x,y,headline,14,'B',ink)
 return para(x,y+21,body,w)
def note(y,head,body,h=86):
 box(48,y,516,h,pale);box(48,y,4,h,green);label(64,y+22,head,12,'B',green)
 yy=para(64,y+42,body,482,10.9,15)
 assert yy-15<y+h-5,(num,head,yy)
def table(y,head,rows,widths,z=10.6,ld=14,pad=9):
 box(48,y,516,27,ink);x=48
 for name,w in zip(head,widths):
  label(x+10,y+18,name,9,'B',white);x+=w
 y+=27
 for i,row in enumerate(rows):
  ht=max(len(simpleSplit(s,'S' if j else 'B',z,widths[j]-20)) for j,s in enumerate(row))*ld+pad*2
  if i%2==0:box(48,y,516,ht,pale)
  x=48
  for j,(s,w) in enumerate(zip(row,widths)):
   para(x+10,y+pad+z,s,w-20,z,ld,text if j else ink,'S' if j else 'B');x+=w
  y+=ht;box(48,y,516,.5,rule)
 return y
page(1,'1up Edge Lights','OVERVIEW')
label(48,134,'Accessibility overlay for REMATCH',16,'S',green)
para(48,167,'A player with double vision can struggle to distinguish closely grouped markers on the minimap. Edge Lights turns those markers into larger lights along the edges of the screen, so the player can use peripheral vision during play.',516,12.4,18)
c.drawImage('docs/1up-menu.png',336,792-238-343,228,343,mask='auto')
y=section(255,'What the player sees','A light indicates the direction of a likely teammate. Brighter lights generally mean closer teammates. A separate color identifies the likely ball carrier.',48,263)
y=section(y+19,'What the app does','A separate Windows application reads visible screen pixels. It estimates positions and possession, then draws a transparent overlay. The player controls movement, aiming, passing and shooting.',48,263)
y=section(y+19,'What the app changes','The app saves display and calibration preferences locally. The reviewed source contains no code to open or modify REMATCH files or read game memory.',48,263)
print('overview',y)
label(450,598,'Settings in the reviewed build',9,'S',muted,False) if False else None
label(342,598,'Settings window, shown with default colors',9,'S',muted)
note(624,'Decision for administrators','Real-time direction cues, possession highlighting and briefly retained positions can improve situational awareness. Please assess whether these features are permitted under the rules for the intended competition.',94)
end()
page(2,'From minimap to edge lights','PROCESSING')
y=para(48,139,'The app works from what Windows displays. It estimates gameplay information from pixels and has no direct feed of player coordinates, identities or possession state.')
for idx,(head,body) in enumerate([
('Find the game window','The app checks the foreground window title, process ID and client dimensions. It excludes its own windows. Automatic selection relies on the title. Normal capture pauses when focus leaves the selected window.'),
('Locate the circular map','During calibration, the app searches a lower-right square whose side is 75% of the window’s client height. It checks successive circle estimates before accepting a location. It searches again after resizing or repeated detection failures.'),
('Read the markers','Once aligned, the app samples the map region about every 66 milliseconds, targeting 15 samples per second. It scales the crop to 320 by 320 pixels, samples the center triangle and looks for similarly colored dots or arrows.'),
('Estimate direction and possession','The app uses the visible camera cone to orient the lights. It checks the yellow ball ring, its center color and nearby tracks to infer possession. It can mistake a loose ball or opponent for a teammate.'),
('Maintain continuity','The tracker matches markers by distance and angle across samples. Established tracks can persist for up to 18 missed samples before fading, roughly 1.2 seconds at the target rate. A held light can show a position the player has already left.')]):
 y+=18;box(48,y-14,32,25,pale);label(56,y+3,'0'+str(idx+1),11,'B',green)
 y=section(y+3,head,body,94,470)
print('flow',y)
note(638,'When camera direction is unclear','The app can hold the last direction briefly, then switch to labeled map directions. In that mode, the top light means up on the minimap. It may no longer mean directly ahead of the player.',88)
end()
page(3,'System access and privacy','WINDOWS ACCESS')
y=para(48,139,'The game has already drawn the map when Edge Lights reads it. The program uses Windows screen capture and its own display window, so it has no need for the REMATCH installation path.')
y=table(y+10,['RESOURCE','BEHAVIOR IN THE REVIEWED SOURCE'],[
('Game installation','No access to game executables on disk, saves, configuration files, textures or shaders. No game files are patched or replaced.'),
('Game process','No game memory reads or writes, DLL injection, rendering hooks or internal possession variables. The window process ID helps exclude the app itself.'),
('Screen pixels','Normal tracking reads the map crop. Manual alignment captures the entire selected client area as a still in memory. Other visible windows covering the region may appear in a capture.'),
('Local storage','The app reads its own icon and saves preferences. It does not write captured frames, match recordings or player movement histories to disk.'),
('Input and network','The app registers specific global shortcuts. It does not log general typing, simulate gameplay inputs, inspect packets, upload data or connect to Discord. The contact handle is display text.'),
('Windows integration','No driver, background service, startup registration or anti-cheat bypass appears in the code. A local named mutex prevents a second instance from starting.')],[136,380])
print('access',y)
label(48,y+31,'Where settings are stored',14,'B',ink)
label(48,y+55,r'%LOCALAPPDATA%\EdgeLights\settings.txt',12,'M',green)
y=para(48,y+78,'The app saves colors, brightness, size, style, direction options and calibration values automatically and on exit. Closing the app stops capture. To clear preferences, close it and delete the settings file. Other builds using the same path will also lose those settings.')
print('storage',y)
end()
page(4,'Display and controls','OPERATION')
y=section(142,'Reading the indicators','The app draws either soft glows or bars. Fixed mode uses eight compass directions and can separate several markers in one direction. Moving mode follows the estimated angles. Camera lights default to a 180-degree reversal unless saved settings override it.')
y=para(48,y+4,'At the chosen brightness, the distance multiplier ranges from about 100% nearby to 74% at midrange and 48% far away. A marker pinned to the map rim cannot reveal exact distance beyond it.')
label(48,y+19,'Global shortcuts',14,'B',ink)
y=table(y+32,['HOLD CTRL + ALT','ACTION'],[
('Q','Quit and remove the overlay.'),
('P','Pause or resume tracking.'),
('B','Switch between soft glow and full bar.'),
('W','Toggle indicator size.'),
('R','Select the foreground window and show the minimap preview.'),
('M','Freeze the selected client area for manual center and rim alignment.'),
('K','Resample the player triangle to relearn team color.'),
('F','Switch between camera-relative and map-relative directions.'),
('D','Rotate camera-relative lights by 180 degrees.'),
('T','Display four test bars for eight seconds.')],[126,390],10.8,14,7)
print('controls',y)
note(621,'Screen sharing check','Share the entire display and press Ctrl + Alt + T. Ask the viewer to confirm all four bars. The app does not request capture exclusion, but sharing only the game window can omit the separate overlay.',96)
end()
page(5,'Windows API reference','SOURCE INSPECTION')
y=para(48,139,'The reviewed C# application uses Windows Forms, System.Drawing and Windows system libraries. The following calls identify the main points of interaction with the desktop.')
y=table(y+8,['CALL OR API GROUP','PURPOSE'],[
('GetForegroundWindow, GetWindowText, IsWindow','Identify the focused window, check its title and validate a manually selected window handle.'),
('GetWindowThreadProcessId','Retrieve a process ID to exclude the overlay’s own windows. The app does not open the game process for memory access.'),
('GetClientRect, ClientToScreen, SetProcessDPIAware','Translate the game’s client area into desktop coordinates and align capture with the display.'),
('Graphics.CopyFromScreen','Copy visible pixels into an in-memory bitmap for calibration or tracking.'),
('UpdateLayeredWindow, SetWindowPos','Draw the transparent, click-through overlay above the game using a separate Windows window.'),
('CreateCompatibleDC, SelectObject, DeleteObject, DeleteDC','Prepare the Windows graphics context, select the bitmap and release temporary drawing resources.'),
('RegisterHotKey','Register ten Ctrl + Alt shortcuts for the app’s own controls. The game still receives player input directly.')],[184,332],10.5,14,8)
print('api',y)
y=section(y+29,'Game memory and input','The source contains no calls to ReadProcessMemory, WriteProcessMemory, VirtualAllocEx or CreateRemoteThread. It does not scan game memory, inject code or send keyboard, mouse or controller commands to perform actions such as passing, aiming or shooting.')
y=section(y+12,'Network and anti-cheat','The app does not inspect game traffic, send telemetry or connect to remote services. The review found no code to disable anti-cheat, conceal the process or hide the overlay from capture. These findings apply to the identified build.')
print('api end',y)
end()
page(6,'Build verification','REVIEW EVIDENCE')
para(48,139,'The review covers the Windows Forms application below. The accompanying source package contains the C# source, icon, build and verification scripts, test harness and instructions.')
box(48,182,516,138,ink)
label(64,205,'RELEASE     /     WINDOWS     /     .NET FRAMEWORK',9,'B',lime)
label(64,231,'1upEdgeLights.exe',16,'B',white)
label(548,231,'50,176 bytes',11,'S',white,True)
for j,ext in enumerate(['exe','cs']):
 fn='1upEdgeLights.'+ext
 digest=hashlib.sha256(pathlib.Path(('release/' if ext=='exe' else 'src/')+fn).read_bytes()).hexdigest().upper()
 label(64,252+j*34,fn+'    /    SHA-256',9,'S',lime);label(64,266+j*34,digest,10.7,'M',white)
y=section(349,'What was verified','A local rebuild matched the release outside two compiler-generated fields, the PE timestamp and module ID. The verification script checks these specific offsets. Use the full executable hash above to identify an exact copy of the distributed file.')
y=section(y+13,'What the tests demonstrate','All 128 simulated direction and color-release checks passed. Of 180 replay samples, the detector flagged 70 for teammate possession. Each of those had one carrier track and one carrier light. This checks internal consistency. It does not establish that the correct player was identified.')
y=section(y+12,'Where to inspect the code','Line references below apply to the source identified above. The test harness writes its own build and preview files separately. Private replay frames are excluded from the source package.')
y=table(y+3,['SOURCE LINES','REVIEW AREA'],[('1-252','Window selection, team color sampling and map calibration'),('253-463','Screen capture, marker analysis, possession and camera estimates'),('464-587','Tracking, brightness and layered window drawing'),('588 onward','Manual alignment, preferences, global shortcuts and startup')],[126,390],10.2,13,5)
print('evidence',y)
para(48,y+21,'This review does not certify anti-cheat compatibility, live accuracy, performance impact or competitive eligibility. Those questions require separate evaluation.',516,10.5,14,green,'B')
end()
c.save()
pdf=pypdf.PdfReader(out)
alltext=' '.join(p.extract_text() for p in pdf.pages)
assert len(pdf.pages)==6
for ext in ('cs','exe'):
 assert hashlib.sha256(pathlib.Path(('release/' if ext=='exe' else 'src/')+'1upEdgeLights.'+ext).read_bytes()).hexdigest().upper() in alltext


