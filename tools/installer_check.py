"""Checks the installer: whose icon is whose, over updates, renames, both editions side by side, and removal.

    python installer_check.py <ordinary edition> <tights edition> <empty working folder>

Small copies of both setups (their own AppIds, no clips, nothing is started) and one of version 1.3 are made and really run, once
in a folder with plain letters and once in one with Arabic letters, as under an Arabic Windows user name. The two editions go into
their real folder names, one of which begins like the other. The icons it makes begin with "Zz" and are gone at the end.
Never run a setup from Git Bash: it turns /VERYSILENT into a path.
"""
import os, re, shutil, subprocess, sys, time, winreg, msvcrt

ordinary, tights, work = [os.path.abspath(p) for p in sys.argv[1:4]]
ISCC = os.path.expandvars(r'%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe')
OLD = 'b020d6b'                                          # the ordinary edition's installer of version 1.3
sys.stdout.reconfigure(encoding='utf-8')
ask = '[Console]::OutputEncoding=[Text.Encoding]::UTF8;[Environment]::GetFolderPath("Desktop");[Environment]::GetFolderPath("Programs")'
DESK, MENU = subprocess.check_output(['powershell', '-NoProfile', '-Command', ask]).decode('utf-8').split('\r\n')[:2]
RUN = r'Software\Microsoft\Windows\CurrentVersion\Run'
bad = []

def small(edition, tag, number, script=None):
    """A copy of this edition's setup that shares nothing with the real one."""
    folder = os.path.join(work, tag)
    s = script or open(edition + '/installer.iss', encoding='utf-8-sig').read()
    s, n = re.subn(r'#define Id "\{[^}]*\}"', '#define Id "{6E0B2C54-7C1B-4E0F-9B55-A2D5A1F0%s}"' % number, s); assert n == 1
    s, n = re.subn(r'#define OutFolder ".*"|OutputDir=\.\.\\Share-Azusa', lambda m: '#define OutFolder "out"' if m[0][0] == '#' else 'OutputDir=out', s); assert n == 1
    for a, b in [('ValueName: "{#RunName}"', 'ValueName: "{#RunName}Trial%s"' % number), ("'{#RunName}'", "'{#RunName}Trial%s'" % number), ('assets\\*.az"; DestDir', 'assets\\none.az"; DestDir')]:
        assert a in s, a
        s = s.replace(a, b)
    s = s.replace('ValueName: "Azusa"', 'ValueName: "AzusaTrialNone"')
    s, n = re.subn(r'(\[(?:Run|UninstallRun)\]\n(?:;.*\n)*)(Filename)', r'\1;\2', s); assert n == 2
    for d in ('assets', 'installer'): os.makedirs(os.path.join(folder, d), exist_ok=True)
    open(folder + '/installer.iss', 'w', encoding='utf-8-sig').write(s); open(folder + '/assets/none.az', 'wb').write(b'x')
    for f in ('Azusa.exe', 'layout.txt', 'README.txt', 'README-en.txt', 'azusa.ico', 'installer/wizard.bmp', 'installer/wizard-small.bmp'): shutil.copy(edition + '/' + f, folder + '/' + f)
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

def autostart(number):
    k = winreg.OpenKey(winreg.HKEY_CURRENT_USER, RUN); i = 0; found = 0
    try:
        while True: found += winreg.EnumValue(k, i)[0].endswith('Trial' + number); i += 1
    except OSError: return found

def runs(place, z, a, b, old, na, nb):
    """z: how every name here begins, so that they are told apart."""
    one, two = os.path.join(work, place, 'Desktop Buddy Classic'), os.path.join(work, place, 'Desktop Buddy')
    def owner(path):
        d = open(path, 'rb').read()
        return 'classic' if 'Buddy Classic'.encode('utf-16le') in d else 'tights' if 'Buddy'.encode('utf-16le') in d else 'other'
    def expect(what, want, menu=None, also=True):
        got = [{f[len(z):-4]: owner(p + '\\' + f) for f in os.listdir(p) if f.startswith(z)} for p in (DESK, MENU)]
        ok = got[0] == want and got[1] == (want if menu is None else menu) and also
        if not ok: bad.append(what)
        print('OK ' if ok else 'BAD', place, '|', what, '' if ok else (got, also))
    C, T = 'classic', 'tights'
    install(a, one, z + '1'); install(b, two, z + '2', '/TASKS=desktopicon,startup'); expect('both editions', {'1': C, '2': T}, also=autostart(nb) == 1)
    remove(two); expect('tights removed: the ordinary one keeps its icons', {'1': C}, also=not os.path.exists(two) and autostart(nb) == 0)
    install(b, two, z + '1'); expect('both have the same name', {'1': C, '1 2': T})
    install(b, two); expect('updated: no further number', {'1': C, '1 2': T})
    settings(two, 'language=en\r\nname=%s3\r\n' % z); install(b, two); expect('renamed in her settings, then updated', {'1': C, '3': T})
    install(a, one, z + '4'); install(b, two, z + '1'); expect('the freed name is taken', {'4': C, '1': T})
    remove(one); expect('ordinary removed: the tights one keeps its icons', {'1': T})
    lock = open(two + r'\layout.txt', 'r+b'); msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
    code = install(b, two, z + '5'); lock.close(); expect('an update that fails leaves the icon', {'1': T}, also=code != 0)
    install(b, two, z + '5', '/MERGETASKS=!desktopicon'); expect('desktop icon turned off', {}, {'5': T})
    strange = DESK + '\\' + z + '5.lnk'; open(strange, 'wb').write(b'somebody else')
    remove(two); expect('a strange icon of that name stays', {'5': 'other'}, {}); os.remove(strange)
    install(old, one); settings(one, 'language=en\r\nname=%s6\r\n' % z)
    azusa = (os.path.exists(DESK + r'\Azusa.lnk'), os.path.exists(MENU + r'\Azusa.lnk'))
    install(a, one); expect('1.3 updated', {'6': C}, also=azusa == (True, True) and not os.path.exists(DESK + r'\Azusa.lnk') and not os.path.exists(MENU + r'\Azusa.lnk'))
    foreign = 'ЩМяŞ小'            # letters that hardly any old code page has together: what an Arabic name is to an English Windows
    install(a, one, z + foreign); said = open(one + r'\setup.txt', encoding='utf-8-sig').read() if os.path.exists(one + r'\setup.txt') else ''
    expect('letters unknown to the old code page', {foreign: C}, also='name=' + z + foreign in said)
    settings(one, 'language=en\r\nname=%s\r\n' % (z + foreign.lower())); install(a, one); expect('only small and capital letters changed', {foreign.lower(): C})
    remove(one); expect('all removed', {}, also=not os.path.exists(one))

before = [set(os.listdir(p)) for p in (DESK, MENU)]
assert not any(f.startswith('Zz') or f == 'Azusa.lnk' for p in before for f in p), 'icons named Zz... or Azusa are there already'
script = subprocess.check_output(['git', '-C', ordinary, 'show', OLD + ':installer.iss']).decode('utf-8-sig').replace('\r\n', '\n')
setups = [(small(ordinary, 'c' + k, 'D%s1' % k), small(tights, 't' + k, 'D%s2' % k), small(ordinary, 'o' + k, 'D%s1' % k, script), 'D%s1' % k, 'D%s2' % k) for k in ('A', 'B')]
for (place, z), s in zip([('Plain', 'ZzP'), ('ميمي', 'ZzA')], setups): runs(place, z, *s)
after = [set(os.listdir(p)) for p in (DESK, MENU)]
for p, x, y in zip((DESK, MENU), before, after):         # after a failure: what these copies left behind
    for f in y - x:
        if f.startswith('Zz') and work.encode('utf-16le') in open(p + '\\' + f, 'rb').read(): os.remove(p + '\\' + f)
if after != before: bad.append('desktop and Start menu are as before'); print([x ^ y for x, y in zip(before, after)])
print('INSTALLER OK' if not bad else 'FAILED: %d' % len(bad))
sys.exit(bool(bad))
