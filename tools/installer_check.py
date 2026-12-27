"""Checks the installer: whose icon is whose, over updates, renames, a fork beside her, and removal.

    python installer_check.py <folder of the project, with Azusa.exe built> <empty working folder> [<commit or tag of version 1.3>]

Small copies of the setup (their own AppIds, no clips, nothing is started) are made and really run: this one, the same as a
fork called "... Classic", and version 1.3; once in a folder with plain letters and once in one with Arabic letters, as under an
Arabic Windows user name. The folder names of the two begin alike. The icons it makes begin with "Zz" and are gone at the end.
Needs Inno Setup 6, and the tag v1.3 of this repository (git fetch --tags). Never run a setup from Git Bash: it turns /VERYSILENT into a path.
"""
import os, re, shutil, subprocess, sys, time, winreg, msvcrt

project, work = [os.path.abspath(p) for p in sys.argv[1:3]]
ISCC = os.path.expandvars(r'%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe')
OLD = sys.argv[3] if len(sys.argv) > 3 else 'v1.3'
SCRIPT = open(project + '/installer.iss', encoding='utf-8-sig').read()
APP, FORMER = [re.search(r'#define %s "(.*)"' % w, SCRIPT)[1] for w in ('Folder', 'OldApp')]
sys.stdout.reconfigure(encoding='utf-8')
ask = '[Console]::OutputEncoding=[Text.Encoding]::UTF8;[Environment]::GetFolderPath("Desktop");[Environment]::GetFolderPath("Programs")'
DESK, MENU = subprocess.check_output(['powershell', '-NoProfile', '-Command', ask]).decode('utf-8').split('\r\n')[:2]
RUN = r'Software\Microsoft\Windows\CurrentVersion\Run'
bad = []

def small(tag, number, s):
    """A copy of this setup that shares nothing with the real one."""
    folder = os.path.join(work, tag)
    s, n = re.subn(r'#define Id "\{[^}]*\}"', '#define Id "{6E0B2C54-7C1B-4E0F-9B55-A2D5A1F0%s}"' % number, s); assert n == 1
    s, n = re.subn(r'#define OutFolder ".*"|OutputDir=\.\.\\Share-Azusa', lambda m: '#define OutFolder "out"' if m[0][0] == '#' else 'OutputDir=out', s); assert n == 1
    for a, b in [('ValueName: "{#RunName}"', 'ValueName: "{#RunName}Trial%s"' % number), ("'{#RunName}'", "'{#RunName}Trial%s'" % number), ('assets\\*.az"; DestDir', 'assets\\none.az"; DestDir')]:
        assert a in s, a
        s = s.replace(a, b)
    s = s.replace('ValueName: "Azusa"', 'ValueName: "AzusaTrialNone"')
    s, n = re.subn(r'(\[(?:Run|UninstallRun)\]\n(?:;.*\n)*)(Filename)', r'\1;\2', s); assert n == 2
    for d in ('assets', 'installer'): os.makedirs(os.path.join(folder, d), exist_ok=True)
    open(folder + '/installer.iss', 'w', encoding='utf-8-sig').write(s); open(folder + '/assets/none.az', 'wb').write(b'x')
    for f in ('Azusa.exe', 'layout.txt', 'README.txt', 'LICENSE', 'ACCEPTABLE-USE.md', 'azusa.ico', 'installer/wizard.bmp', 'installer/wizard-small.bmp'): shutil.copy(project + '/' + f, folder + '/' + f)
    shutil.copy(project + '/README.txt', folder + '/README-en.txt')    # 1.3 packs a second guide
    r = subprocess.run([ISCC, 'installer.iss'], cwd=folder, capture_output=True, text=True)
    assert r.returncode == 0, r.stdout[-500:] + r.stderr
    return os.path.join(folder, 'out', os.listdir(folder + '/out')[0])

def install(setup, folder, name=None, *more):
    return subprocess.run([setup, '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/LANG=en', '/DIR=' + folder] + (['/PETNAME=' + name] if name else []) + list(more), timeout=90).returncode

def remove(folder):
    subprocess.run([folder + r'\unins000.exe', '/VERYSILENT', '/SUPPRESSMSGBOXES'], timeout=90)
    for _ in range(50):
        if not os.path.exists(folder): break
        time.sleep(.1)

def settings(folder, text):
    if os.path.exists(folder + r'\setup.txt'): os.remove(folder + r'\setup.txt')
    open(folder + r'\settings.txt', 'w', encoding='utf-8', newline='').write(text)

def notice(folder):
    """What the setup tells her about the notice from Claude Code ('': nothing)."""
    if not os.path.exists(folder + r'\setup.txt'): return ''
    return ''.join(re.findall(r'^claude=(.*)$', open(folder + r'\setup.txt', encoding='utf-8-sig').read(), re.M))

def autostart(number):
    k = winreg.OpenKey(winreg.HKEY_CURRENT_USER, RUN); i = 0; found = 0
    try:
        while True: found += winreg.EnumValue(k, i)[0].endswith('Trial' + number); i += 1
    except OSError: return found

def runs(place, z, a, b, old, na, nb):
    """z: how every name here begins, so that they are told apart."""
    one, two = os.path.join(work, place, APP + ' Classic'), os.path.join(work, place, APP)
    def owner(path):
        d = open(path, 'rb').read()
        return 'classic' if (APP + ' Classic').encode('utf-16le') in d else 'this' if APP.encode('utf-16le') in d else 'other'
    def expect(what, want, menu=None, also=True):
        got = [{f[len(z):-4]: owner(p + '\\' + f) for f in os.listdir(p) if f.startswith(z)} for p in (DESK, MENU)]
        ok = got[0] == want and got[1] == (want if menu is None else menu) and also
        if not ok: bad.append(what)
        print('OK ' if ok else 'BAD', place, '|', what, '' if ok else (got, also))
    C, T = 'classic', 'this'
    install(a, one, z + '1'); install(b, two, z + '2', '/TASKS=desktopicon,startup'); expect('she and a fork', {'1': C, '2': T}, also=autostart(nb) == 1 and notice(one) == '1' and notice(two) == '0')
    remove(two); expect('removed: the fork keeps its icons', {'1': C}, also=not os.path.exists(two) and autostart(nb) == 0)
    install(b, two, z + '1'); expect('both have the same name', {'1': C, '1 2': T})
    install(b, two); expect('updated: no further number', {'1': C, '1 2': T})
    settings(two, 'language=en\r\nname=%s3\r\n' % z); install(b, two); expect('renamed in her settings, then updated', {'1': C, '3': T}, also=notice(two) == '')
    install(a, one, z + '4'); install(b, two, z + '1'); expect('the freed name is taken', {'4': C, '1': T})
    remove(one); expect('the fork removed: she keeps her icons', {'1': T})
    lock = open(two + r'\layout.txt', 'r+b'); msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
    code = install(b, two, z + '5'); lock.close(); expect('an update that fails leaves the icon', {'1': T}, also=code != 0)
    install(b, two, z + '5', '/MERGETASKS=!desktopicon'); expect('desktop icon turned off', {}, {'5': T})
    strange = DESK + '\\' + z + '5.lnk'; open(strange, 'wb').write(b'somebody else')
    remove(two); expect('a strange icon of that name stays', {'5': 'other'}, {}); os.remove(strange)
    former = [p + '\\' + FORMER + '.lnk' for p in (DESK, MENU)]
    install(old, two); settings(two, 'language=en\r\nname=%s6\r\n' % z); there = [os.path.exists(p) for p in former]
    install(b, two); expect('1.3 updated', {'6': T}, also=there == [True, True] and not any(os.path.exists(p) for p in former))
    foreign = 'ЩМяŞ小'            # letters that hardly any old code page has together: what an Arabic name is to an English Windows
    install(b, two, z + foreign); said = open(two + r'\setup.txt', encoding='utf-8-sig').read() if os.path.exists(two + r'\setup.txt') else ''
    expect('letters unknown to the old code page', {foreign: T}, also='name=' + z + foreign in said)
    settings(two, 'language=en\r\nname=%s\r\n' % (z + foreign.lower())); install(b, two); expect('only small and capital letters changed', {foreign.lower(): T})
    remove(two); expect('all removed', {}, also=not os.path.exists(two))

before = [set(os.listdir(p)) for p in (DESK, MENU)]
assert not any(f.startswith('Zz') or f == FORMER + '.lnk' for p in before for f in p), 'icons named Zz... or %s are there already' % FORMER
script = subprocess.check_output(['git', '-C', project, 'show', OLD + ':installer.iss']).decode('utf-8-sig').replace('\r\n', '\n')
other = re.sub(r'(#define (?:App|Folder|SetupFile) ".*)"', r'\1 Classic"', SCRIPT)
setups = [(small('c' + k, 'D%s1' % k, other), small('t' + k, 'D%s2' % k, SCRIPT), small('o' + k, 'D%s2' % k, script), 'D%s1' % k, 'D%s2' % k) for k in ('A', 'B')]
for (place, z), s in zip([('Plain', 'ZzP'), ('ميمي', 'ZzA')], setups): runs(place, z, *s)
after = [set(os.listdir(p)) for p in (DESK, MENU)]
for p, x, y in zip((DESK, MENU), before, after):         # after a failure: what these copies left behind
    for f in y - x:
        if f.startswith('Zz') and work.encode('utf-16le') in open(p + '\\' + f, 'rb').read(): os.remove(p + '\\' + f)
if after != before: bad.append('desktop and Start menu are as before'); print([x ^ y for x, y in zip(before, after)])
print('INSTALLER OK' if not bad else 'FAILED: %d' % len(bad))
sys.exit(bool(bad))
