"""Deploy a publish folder to site119017 and prove it is serving before calling it done.

Usage: python3 deploy4.py NEW_DIR PREV_DIR
Only files whose SHA-256 differs from PREV_DIR are uploaded, so a same-size change is never
dropped. PREV_DIR must be the folder that is currently live.

After the files land, the script asks the site itself: /health must answer 200 with a status field,
and /app/ must serve the page with a script tag. If either fails, it puts PREV_DIR's files back,
asks again, and exits non-zero saying so. A deploy that cannot prove itself is a failed deploy, not
a deploy with a caveat.
"""
import ftplib, os, time, io, hashlib, sys, json, urllib.request

HOST = os.environ.get('MIYAR_FTP_HOST', 'site119017.siteasp.net')
USER = os.environ.get('MIYAR_FTP_USER', 'site119017')
PASS = os.environ.get('MIYAR_FTP_PASS', '')
SITE = 'https://miyar.runasp.net'

if not PASS:
    sys.exit('MIYAR_FTP_PASS is not set. Export the hosting FTP password before deploying.')

new, prev = sys.argv[1], sys.argv[2]


def sha(p):
    return hashlib.sha256(open(p, 'rb').read()).hexdigest()


def diff_files(a_dir, b_dir):
    out = []
    for dp, _, fns in os.walk(a_dir):
        for n in fns:
            b = os.path.join(dp, n)
            rel = os.path.relpath(b, a_dir)
            other = os.path.join(b_dir, rel)
            if not os.path.exists(other) or sha(other) != sha(b):
                out.append(rel)
    return out


def upload(files, root):
    f = ftplib.FTP(HOST)
    f.login(USER, PASS)
    f.set_pasv(True)
    f.storbinary('STOR /wwwroot/app_offline.htm', io.BytesIO(b'<html><body>Updating</body></html>'))
    print('offline', flush=True)
    time.sleep(8)
    for rel in files:
        rp = '/wwwroot/' + rel.replace(os.sep, '/')
        d = os.path.dirname(rp)
        try:
            f.cwd(d)
        except Exception:
            try:
                f.mkd(d)
            except Exception:
                pass
            f.cwd(d)
        with open(os.path.join(root, rel), 'rb') as fh:
            f.storbinary('STOR ' + os.path.basename(rp), fh)
        print('up', rel, flush=True)
    f.delete('/wwwroot/app_offline.htm')
    f.quit()


def health():
    """(ok, why) - the site's own answer, not our assumption about it."""
    try:
        with urllib.request.urlopen(SITE + '/health', timeout=15) as r:
            body = r.read().decode('utf-8', 'replace')
            if r.status != 200:
                return False, f'/health {r.status}'
            if 'miyar-api' not in body:
                return False, '/health did not answer with the api identity'
    except Exception as e:
        return False, f'/health failed: {e}'

    try:
        with urllib.request.urlopen(SITE + '/app/', timeout=15) as r:
            body = r.read().decode('utf-8', 'replace')
            if r.status != 200 or '<script' not in body:
                return False, f'/app/ {r.status}'
    except Exception as e:
        return False, f'/app/ failed: {e}'

    return True, 'health ok, app serving'


def wait_healthy(tries=14, pause=5):
    why = ''
    for _ in range(tries):
        ok, why = health()
        if ok:
            return True, why
        time.sleep(pause)
    return False, why


files = diff_files(new, prev)
if not files:
    print('nothing to deploy')
    raise SystemExit(0)

upload(files, new)

ok, why = wait_healthy()
if ok:
    print(f'DEPLOYED AND SERVING - {why} ({len(files)} files)')
    raise SystemExit(0)

print(f'NEW BUILD NOT SERVING: {why} - rolling back to {prev}', flush=True)
back = diff_files(prev, new)
upload(back, prev)
ok, why = wait_healthy(tries=8)
if ok:
    print(f'ROLLED BACK - the previous build is serving again ({why}). The new build did not start.')
    raise SystemExit(2)

print(f'ROLLBACK DID NOT RECOVER THE SITE: {why} - the site is DOWN, say it first.')
raise SystemExit(3)
