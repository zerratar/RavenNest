# Turns the Fandom wiki's database dump (MediaWiki XML, full history) into the website wiki's import file.
#
#   python -I convert.py <ravenfall_pages_full.xml> <out.json>
#
# Every article (namespace 0) and category page (14) is kept with all its revisions, each converted to Markdown:
# the templates this wiki uses are expanded first (parameters, #if, #ifeq, #switch and the magic words; Lua modules
# and Fandom's own widgets are left out), then the wikitext is turned into the Markdown the website renders (Markdig
# with pipe tables, definition lists and heading ids; no raw HTML). Redirects become aliases of their page, and the
# categories, the authors and the files a page shows are listed with it. Templates, files, users and modules are
# not pages of their own. See docs/wiki-design.md in the game repo.
import json, os, re, sys
import xml.etree.ElementTree as ET

NS = {'m': 'http://www.mediawiki.org/xml/export-0.11/'}
SITENAME = 'Ravenfall Wiki'

# ---------------------------------------------------------------------------------------------------------------
# reading the dump

def read_dump(path):
    root = ET.parse(path).getroot()
    pages = []
    for p in root.findall('m:page', NS):
        revs = []
        for r in p.findall('m:revision', NS):
            c = r.find('m:contributor', NS)
            user = None
            if c is not None:
                u = c.find('m:username', NS)
                user = u.text if u is not None else None
            comment = r.find('m:comment', NS)
            revs.append({
                'id': int(r.find('m:id', NS).text),
                'timestamp': r.find('m:timestamp', NS).text,
                'author': user or 'An anonymous editor',
                'summary': comment.text if comment is not None and comment.text else '',
                'text': r.find('m:text', NS).text or '',
            })
        redirect = p.find('m:redirect', NS)
        pages.append({
            'title': p.find('m:title', NS).text,
            'ns': int(p.find('m:ns', NS).text),
            'redirect': redirect.get('title') if redirect is not None else None,
            'revisions': revs,
        })
    return pages


def norm_title(t):
    t = t.replace('_', ' ').strip()
    t = re.sub(r'\s+', ' ', t)
    return t[:1].upper() + t[1:] if t else t


# ---------------------------------------------------------------------------------------------------------------
# template expansion (the parts of MediaWiki's preprocessor this wiki uses)

class Expander:
    # templates that are Fandom furniture or page maintenance: nothing to show on our pages
    DROPPED = {'Documentation', 'Stub', 'Tocright', 'Toc', 'Clear', 'Delete', 'Disambiguation'}

    def __init__(self, templates):
        self.templates = templates  # normalized name -> wikitext

    def expand(self, text, args=None, title='', depth=0):
        if depth > 40 or '{{' not in text:
            return text
        out = []
        i = 0
        n = len(text)
        while i < n:
            j = text.find('{{', i)
            if j < 0:
                out.append(text[i:])
                break
            out.append(text[i:j])
            if text.startswith('{{{', j):
                end = self.match(text, j, 3)
                if end > 0:
                    inner = text[j + 3:end]
                    parts = self.split(inner)
                    name = self.expand(parts[0], args, title, depth + 1).strip()
                    if args is not None and name in args:
                        out.append(args[name])
                    elif len(parts) > 1:
                        out.append(self.expand('|'.join(parts[1:]), args, title, depth + 1))
                    else:
                        out.append('')  # an unset parameter shows nothing (MediaWiki shows the braces)
                    i = end + 3
                    continue
            end = self.match(text, j, 2)
            if end < 0:
                out.append(text[j:j + 2])
                i = j + 2
                continue
            out.append(self.call(text[j + 2:end], args, title, depth))
            i = end + 2
        return ''.join(out)

    @staticmethod
    def match(text, start, width):
        # the end of the {{ (width 2) or {{{ (width 3) that opens at start, nesting counted
        i = start + width
        stack = [width]
        n = len(text)
        while i < n:
            if text.startswith('{{{', i) and not text.startswith('{{{{', i):
                stack.append(3); i += 3; continue
            if text.startswith('{{', i):
                stack.append(2); i += 2; continue
            if text.startswith('}}}', i) and stack[-1] == 3:
                stack.pop(); i += 3
                if not stack: return i - 3
                continue
            if text.startswith('}}', i):
                if stack[-1] == 3:
                    # "}}" closing a {{{ that was really a {{ followed by {: treat as 2
                    stack[-1] = 2
                stack.pop(); i += 2
                if not stack: return i - 2
                continue
            i += 1
        return -1

    @staticmethod
    def split(inner):
        # splits on the | that are not inside nested braces or links
        parts, depth_b, depth_l, cur, i = [], 0, 0, [], 0
        while i < len(inner):
            if inner.startswith('{{', i): depth_b += 1; cur.append('{{'); i += 2; continue
            if inner.startswith('}}', i) and depth_b > 0: depth_b -= 1; cur.append('}}'); i += 2; continue
            if inner.startswith('[[', i): depth_l += 1; cur.append('[['); i += 2; continue
            if inner.startswith(']]', i) and depth_l > 0: depth_l -= 1; cur.append(']]'); i += 2; continue
            ch = inner[i]
            if ch == '|' and depth_b == 0 and depth_l == 0:
                parts.append(''.join(cur)); cur = []
            else:
                cur.append(ch)
            i += 1
        parts.append(''.join(cur))
        return parts

    def call(self, inner, args, title, depth):
        parts = self.split(inner)
        head = parts[0]
        colon = head.find(':')
        if head.lstrip().startswith('#') and colon > 0:
            fn = head[:colon].strip().lower()
            first = head[colon + 1:]
            return self.function(fn, [first] + parts[1:], args, title, depth)
        name = self.expand(head, args, title, depth + 1).strip()
        magic = {'SITENAME': SITENAME, 'PAGENAME': title, 'FULLPAGENAME': title, 'NAMESPACE': '',
                 'PAGENAMEE': title.replace(' ', '_'), '!': '|', 'topic': 'Ravenfall'}
        if name in magic:
            return magic[name]
        if name.startswith('subst:') or name.startswith('safesubst:'):
            name = name.split(':', 1)[1]
        key = norm_title(name[len('Template:'):] if name.startswith('Template:') else name)
        if key in self.DROPPED:
            return ''
        # the hatnotes are Lua modules on Fandom: written out here
        if key in ('Main', 'Main article', 'See also', 'Further'):
            targets = [self.expand(p, args, title, depth + 1).strip() for p in parts[1:] if '=' not in p]
            targets = [t for t in targets if t]
            if not targets:
                return ''
            word = 'Main article' if key.startswith('Main') else ('Further reading' if key == 'Further' else 'See also')
            return "''" + word + ': ' + ', '.join('[[' + t + ']]' for t in targets) + "''\n"
        body = self.templates.get(key)
        if body is None:
            return ''
        targs = {}
        pos = 1
        for p in parts[1:]:
            m = re.match(r'^\s*([^=\[\]{}|]+?)\s*=(.*)$', p, re.S)
            if m:
                targs[m.group(1).strip()] = self.expand(m.group(2), args, title, depth + 1).strip()
            else:
                targs[str(pos)] = self.expand(p, args, title, depth + 1)
                pos += 1
        return self.expand(self.body(body), targs, title, depth + 1)

    @staticmethod
    def body(text):
        m = re.search(r'<onlyinclude>(.*?)</onlyinclude>', text, re.S)
        if m:
            text = m.group(1)
        text = re.sub(r'<noinclude>.*?(</noinclude>|$)', '', text, flags=re.S)
        text = re.sub(r'</?includeonly>', '', text)
        return text

    def function(self, fn, parts, args, title, depth):
        ex = lambda s: self.expand(s, args, title, depth + 1)
        if fn == '#if':
            cond = ex(parts[0]).strip()
            branch = parts[1] if cond else (parts[2] if len(parts) > 2 else '')
            return ex(branch).strip() if len(parts) > 1 else ''
        if fn == '#ifeq':
            a = ex(parts[0]).strip(); b = ex(parts[1]).strip() if len(parts) > 1 else ''
            same = a == b
            try:
                same = same or float(a) == float(b)
            except ValueError:
                pass
            branch = parts[2] if same else (parts[3] if len(parts) > 3 else '')
            return ex(branch).strip() if len(parts) > 2 else ''
        if fn == '#switch':
            value = ex(parts[0]).strip()
            default = None
            fall = False
            for p in parts[1:]:
                m = re.match(r'^([^=]*)=(.*)$', p, re.S)
                if m:
                    case = ex(m.group(1)).strip()
                    if fall or case == value:
                        return ex(m.group(2)).strip()
                    if case == '#default':
                        default = m.group(2)
                else:
                    if ex(p).strip() == value:
                        fall = True  # a bare case falls through to the next one with a value
                    else:
                        default = p if p is parts[-1] else default
            return ex(default).strip() if default is not None else ''
        if fn in ('#replace',):
            s = ex(parts[0]); a = ex(parts[1]) if len(parts) > 1 else ''; b = ex(parts[2]) if len(parts) > 2 else ''
            return s.replace(a, b) if a else s
        if fn in ('#len',):
            return str(len(ex(parts[0]).strip()))
        # #invoke (Lua modules), #time, #explode, #pos, #sub and the rest: nothing this wiki's articles need
        return ''


# ---------------------------------------------------------------------------------------------------------------
# pictures: the website's own where it has the same thing (the game's item pictures, skill icons, island pictures),
# so nothing has to be fetched from Fandom. A picture with no match keeps a /wiki/files/ address and shows its name.

WWWROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'src', 'RavenNest.Blazor', 'wwwroot')

# the ones a name cannot find by itself
PICTURES = {
    'RFlogo.png': '/imgs/logo.png',
    'RFlogoSmall.png': '/imgs/logo.png',
    'World cropped.jpg': '/imgs/world_x0y850z0.jpg',
    'Combat.png': '/imgs/icons/skills/CombatLevel.png',
    'Enchanting.png': '/imgs/icons/skills/enchanting.png',
    'Healing.png': '/imgs/icons/skills/healing.png',
    'Health.png': '/imgs/icons/skills/health.png',
    'Ranged.png': '/imgs/icons/skills/ranged.png',
    'Attack.png': '/imgs/icons/skills/Attack.png',
    'Defense.png': '/imgs/icons/skills/Defense.png',
    'Strength.png': '/imgs/icons/skills/Strength.png',
    'Magic.png': '/imgs/icons/skills/Magic.png',
    # the islands: in-game captures (the island camera, HUD hidden, 2026-12-02), not the dashboard's generated pictures
    'HOME.png': '/imgs/islands/home.jpg',
    'AWAY.png': '/imgs/islands/away.jpg',
    'IRONHILL.png': '/imgs/islands/ironhill.jpg',
    'KYO.png': '/imgs/islands/kyo.jpg',
    'HEIM.png': '/imgs/islands/heim.jpg',
    'Atria.png': '/imgs/islands/atria.jpg',
    'Eldara.png': '/imgs/islands/eldara.jpg',
    'GoatMan.png': '/imgs/items/goatman.png',
}


def picture(name):
    if name in PICTURES and os.path.exists(os.path.join(WWWROOT, PICTURES[name].lstrip('/'))):
        return PICTURES[name]
    # an item picture by its name: "BatPet.png" and "Black Cat.png" are bat-pet.png and black-cat.png
    base = os.path.splitext(name)[0]
    words = re.sub(r'(?<=[a-z])(?=[A-Z])', ' ', base).lower().replace('_', ' ').split()
    for candidate in ('-'.join(words), '-'.join(words) + '-pet', '-'.join(w for w in words if w != 'pet') + '-pet'):
        if os.path.exists(os.path.join(WWWROOT, 'imgs', 'items', candidate + '.png')):
            return '/imgs/items/' + candidate + '.png'
    return '/wiki/files/' + name.replace(' ', '_')


# ---------------------------------------------------------------------------------------------------------------
# wikitext to Markdown

def slug(title):
    # the page's address: MediaWiki's, so /wiki/Streamer_Setup_Guide is the same path as on Fandom
    return norm_title(title).replace(' ', '_')


def anchor(text):
    # the id Markdig's auto identifiers give a heading (GitHub style): lower case, spaces to hyphens, punctuation out
    text = text.strip().lower()
    text = re.sub(r'[^\w\- ]', '', text)
    return re.sub(r' ', '-', text)


class Converter:
    def __init__(self, aliases):
        self.aliases = aliases  # normalized title (any case) -> page title

    def link_target(self, target):
        target = target.strip()
        page, _, section = target.partition('#')
        if not page:
            return '#' + anchor(section)
        if page.startswith(':'):
            page = page[1:]
        resolved = self.aliases.get(norm_title(page).lower(), norm_title(page))
        # a redirect may lead to a section of its page (Healing: Combat skills#Healing)
        resolved, _, alias_section = resolved.partition('#')
        section = section or alias_section
        url = '/wiki/' + slug(resolved)
        if section:
            url += '#' + anchor(section)
        return url

    def inline(self, s, files, cell=False):
        # comments, Fandom's layout tags and the tags we have no use for
        s = re.sub(r'<!--.*?-->', '', s, flags=re.S)
        s = re.sub(r'__[A-Z]+__', '', s)
        s = re.sub(r'<mainpage[^>]*/?>', '', s)
        s = re.sub(r'<abbr[^>]*>(.*?)</abbr>', r'\1', s, flags=re.S)
        s = re.sub(r'</?(span|div|u|sup|sub|small|big|center|font|p|cite|var|data|label|content)\b[^>]*>', '', s)
        s = re.sub(r'<nowiki>(.*?)</nowiki>', lambda m: self.escape(m.group(1)), s, flags=re.S)
        s = re.sub(r'<(code|tt)>(.*?)</\1>', lambda m: '`' + re.sub(r"'''?", '', m.group(2)).replace('`', "'") + '`', s, flags=re.S)
        s = re.sub(r'<br\s*/?>', ' ' if cell else '  \n', s)

        # files: [[File:Name.png|thumb|300px|Caption]]
        def file(m):
            parts = m.group(2).split('|')
            name = norm_title(parts[0])
            caption = ''
            thumb = False
            for p in parts[1:]:
                p = p.strip()
                if re.match(r'^(thumb|thumbnail|frame)$', p, re.I):
                    thumb = True
                    continue
                if re.match(r'^(frameless|left|right|center|none|border|upright.*|\d*x?\d+px|link=.*|alt=.*|class=.*)$', p, re.I):
                    continue
                caption = p
            files.add(name)
            alt = re.sub(r'\[\[(?:[^|\]]*\|)?([^\]]*)\]\]', r'\1', caption).replace('[', '').replace(']', '') or name.rsplit('.', 1)[0]
            return '![' + alt + '](' + picture(name) + (' "thumb"' if thumb else '') + ')'
        s = re.sub(r'\[\[(File|Image):([^\]]*)\]\]', file, s, flags=re.I)

        # a page's categories are kept apart from its text (main() reads them from the wikitext)
        s = re.sub(r'\[\[Category:[^\]]*\]\]', '', s, flags=re.I)

        # links
        def link(m):
            target, _, text = m.group(1).partition('|')
            trail = m.group(2) or ''
            t = target.strip()
            low = t.lower()
            if re.match(r'^(w|c|wikipedia|special|project|user|help|mw|fandom)\s*:', low) or low.startswith(':w:'):
                return (text or t.split(':')[-1]) + trail
            label = (text if text else t.lstrip(':')) + trail
            return '[' + label + '](' + self.link_target(t) + ')'
        s = re.sub(r'\[\[([^\[\]]+)\]\]([a-z]*)', link, s)
        s = re.sub(r'\[(https?://[^\s\]]+)\s+([^\]]+)\]', r'[\2](\1)', s)
        s = re.sub(r'\[(https?://[^\s\]]+)\]', r'<\1>', s)

        # bold and italic
        s = re.sub(r"'''''(.+?)'''''", r'***\1***', s)
        s = re.sub(r"'''(.+?)'''", r'**\1**', s)
        s = re.sub(r"''(.+?)''", r'*\1*', s)
        s = s.replace("'''", '').replace("''", '')
        return s

    @staticmethod
    def split_term(s):
        # the first colon outside code, links and addresses ends a definition list's term
        i, n, code, depth = 0, len(s), False, 0
        while i < n:
            ch = s[i]
            if ch == '`':
                code = not code
            elif not code and ch in '[(':
                depth += 1
            elif not code and ch in '])' and depth > 0:
                depth -= 1
            elif ch == ':' and not code and depth == 0 and not s.startswith('://', i):
                return s[:i].strip(), s[i + 1:].strip()
            i += 1
        return s, ''

    @staticmethod
    def escape(s):
        return re.sub(r'([\\`*_\[\]#|<>])', r'\\\1', s)

    def table(self, lines, files):
        # the rows and cells, with each cell's colspan and rowspan read from its attributes
        caption, rows, cur = '', [], None
        for line in lines[1:]:
            st = line.strip()
            if st.startswith('|}'):
                break
            if st.startswith('|+'):
                caption = st[2:].strip()
                continue
            if st.startswith('|-'):
                cur = None
                continue
            if st.startswith('!') or st.startswith('|'):
                if cur is None:
                    cur = []
                    rows.append(cur)
                head = st.startswith('!')
                body = st[1:]
                cells = re.split(r'!!|\|\|', body) if head else body.split('||')
                for c in cells:
                    attrs = ''
                    # "style=...|content": the part before a single | is attributes when it looks like them
                    m = re.match(r'^([^|\[\]{}]*=[^|\[\]{}]*)\|(?!\|)(.*)$', c, re.S)
                    if m:
                        attrs, c = m.group(1), m.group(2)
                    elif re.match(r'^\s*\|', c):
                        c = c.lstrip()[1:]
                    span = lambda name: int((re.search(name + r'\s*=\s*"?(\d+)', attrs) or [0, '1'])[1])
                    cur.append({'head': head, 'text': c.strip(), 'col': span('colspan'), 'row': span('rowspan')})
            elif cur:
                cur[-1]['text'] += ' ' + st  # a cell's text that goes on over more lines
        rows = [r for r in rows if r]
        if not rows:
            return ''

        # the grid: a cell that spans columns or rows fills every place it covers
        grid = []
        for ri, r in enumerate(rows):
            while len(grid) <= ri:
                grid.append([])
            ci = 0
            for c in r:
                while ci < len(grid[ri]) and grid[ri][ci] is not None:
                    ci += 1
                for dr in range(c['row']):
                    while len(grid) <= ri + dr:
                        grid.append([])
                    row = grid[ri + dr]
                    for dc in range(c['col']):
                        while len(row) <= ci + dc:
                            row.append(None)
                        row[ci + dc] = (c, dr == 0 and dc == 0)
                ci += c['col']
        width = max(len(r) for r in grid)
        for r in grid:
            r.extend([None] * (width - len(r)))

        def text(c, cell=True):
            t = self.inline(c['text'], files, cell=cell)
            return re.sub(r'^[*#]\s*', '', t).replace('\n', ' ').replace('|', '\\|').strip()

        # the leading rows of header cells make one header line ("Stats: Aim" for a "Stats" over an "Aim")
        heads = 0
        while heads < len(grid) and all(x is None or x[0]['head'] for x in grid[heads]):
            heads += 1
        out = []
        if caption:
            out += ['**' + self.inline(caption, files, cell=True).strip() + '**', '']
        if heads:
            names = []
            for ci in range(width):
                parts = []
                for ri in range(heads):
                    x = grid[ri][ci]
                    if x is not None:
                        t = text(x[0])
                        if t and (not parts or parts[-1] != t):
                            parts.append(t)
                names.append(': '.join(parts))
            body = grid[heads:]
        else:
            names = [''] * width
            body = grid
        out.append('| ' + ' | '.join(names) + ' |')
        out.append('|' + '---|' * width)
        for r in body:
            cells = []
            for x in r:
                if x is None:
                    cells.append('')
                    continue
                t = text(x[0])
                cells.append('**' + t + '**' if x[0]['head'] and t and not t.startswith('**') else t)
            out.append('| ' + ' | '.join(cells) + ' |')
        return '\n'.join(out)

    def convert(self, text, files):
        text = text.replace('\r\n', '\n')
        text = re.sub(r'<!--.*?-->', '', text, flags=re.S)
        # galleries: a list of pictures
        def gallery(m):
            lines = []
            for l in m.group(1).strip().split('\n'):
                l = l.strip()
                if not l:
                    continue
                name, _, rest = l.partition('|')
                name = re.sub(r'^(File|Image):', '', name.strip(), flags=re.I)
                if '.' not in name:
                    continue
                link = re.search(r'link=([^|]*)', rest)
                caption = re.sub(r'link=[^|]*\|?', '', rest).strip()
                files.add(norm_title(name))
                img = '![' + (re.sub(r'\[\[(?:[^|\]]*\|)?([^\]]*)\]\]', r'\1', caption) or name) + '](' + picture(norm_title(name)) + ')'
                if link and link.group(1).strip():
                    img = '[' + img + '](' + self.link_target(link.group(1)) + ')'
                cap = self.inline(caption, files) if caption else ''
                lines.append('| ' + img + ' | ' + cap.replace('|', '\\|').strip() + ' |')
            # a gallery is a small table, picture and name: compact where the pets and masks are listed
            return ('\n\n| Picture | Name |\n|---|---|\n' + '\n'.join(lines) + '\n\n') if lines else ''
        text = re.sub(r'<gallery[^>]*>(.*?)</gallery>', gallery, text, flags=re.S)
        # preformatted and code blocks
        blocks = []
        def keep(m):
            blocks.append(m.group(2).strip('\n'))
            return '\n@@BLOCK' + str(len(blocks) - 1) + '@@\n'
        text = re.sub(r'<(pre|syntaxhighlight)[^>]*>(.*?)</\1>', keep, text, flags=re.S)
        # portable infoboxes left over from the templates: a small table of label and value
        def infobox(m):
            body = m.group(0)
            title = re.search(r'<title[^>]*>(.*?)</title>', body, re.S)
            rows = re.findall(r'<data[^>]*>\s*<label>(.*?)</label>\s*(?:<default>(.*?)</default>)?\s*</data>', body, re.S)
            out = ['', '| ' + (re.sub(r'<[^>]+>', '', title.group(1)).strip() if title else '') + ' | |', '|---|---|']
            for label, value in rows:
                if value and value.strip():
                    out.append('| ' + label.strip() + ' | ' + value.strip().replace('\n', ' ') + ' |')
            return '\n'.join(out) + '\n' if len(out) > 3 else ''
        text = re.sub(r'<infobox.*?</infobox>', infobox, text, flags=re.S)
        text = re.sub(r'<blockquote>(.*?)</blockquote>', lambda m: '\n\n' + '\n'.join('> ' + l for l in m.group(1).strip().split('\n')) + '\n\n', text, flags=re.S)

        lines = text.split('\n')
        out = []
        i = 0
        list_open = False
        while i < len(lines):
            line = lines[i]
            st = line.strip()
            if st.startswith('{|'):
                tbl = []
                while i < len(lines):
                    tbl.append(lines[i])
                    if lines[i].strip().startswith('|}'):
                        break
                    i += 1
                out.append('')
                out.append(self.table(tbl, files))
                out.append('')
                i += 1
                continue
            m = re.match(r'^(={1,6})\s*(.*?)\s*\1\s*$', st)
            if m:
                level = min(6, len(m.group(1)) + (0 if len(m.group(1)) > 1 else 1))
                out.append('')
                out.append('#' * level + ' ' + re.sub(r'\*\*(.*?)\*\*', r'\1', self.inline(m.group(2), files)).strip())
                out.append('')
                i += 1
                continue
            m = re.match(r'^([*#:;]+)\s*(.*)$', line)
            if m and line[:1] in '*#:;':
                marks, rest = m.group(1), m.group(2)
                if marks[-1] in '*#':
                    depth = len(marks) - 1
                    bullet = '1.' if marks[-1] == '#' else '-'
                    out.append('    ' * depth + bullet + ' ' + self.inline(rest, files).strip())
                elif marks == ';':
                    # ";term:definition" on one line, or terms with their definitions below; a term block starts
                    # a paragraph of its own, terms that follow each other stay together
                    term, defi = self.split_term(self.inline(rest, files).strip())
                    if not (out and out[-1].startswith('@@TERM')):
                        out.append('')
                    out.append('@@TERM' + term)
                    if defi:
                        out.append(':   ' + defi)
                elif set(marks) == {':'}:
                    prev = next((o for o in reversed(out) if o.strip()), '')
                    content = self.inline(rest, files).strip()
                    if out and (out[-1].startswith('@@TERM') or out[-1].startswith(':   ')):
                        out.append(':   ' + content)
                    else:
                        out.append('')
                        out.append(content)
                else:
                    out.append(self.inline(rest, files).strip())
                i += 1
                continue
            out.append(self.inline(line, files))
            i += 1
        md = '\n'.join(o[6:] if o.startswith('@@TERM') else o for o in out)
        md = re.sub(r'@@BLOCK(\d+)@@', lambda m: '```\n' + re.sub(r'<[^>]+>', '', blocks[int(m.group(1))]) + '\n```', md)
        md = re.sub(r'\[\[Category:[^\]]*\]\]', '', md)
        md = re.sub(r'\n{3,}', '\n\n', md)
        # galleries one after another (the pets) are one table
        md = re.sub(r'(\(/[^)\n]*\) \| [^\n]* \|)\n\n\| Picture \| Name \|\n\|---\|---\|\n', r'\1\n', md)
        return md.strip() + '\n'


# ---------------------------------------------------------------------------------------------------------------

def redirect_target(p):
    # the redirect's target with its section: the <redirect> element leaves the section out, the text has it
    m = re.search(r'\[\[([^\]|]+)', p['revisions'][-1]['text'])
    target = m.group(1) if m else p['redirect']
    page, _, section = target.partition('#')
    return norm_title(page) + ('#' + section.replace('_', ' ') if section else '')


UPDATES = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'updates')


def apply_updates(out_pages):
    # Our own changes on top of Fandom's pages (the release passes, docs/wiki-design.md): tools/wiki-import/updates/
    # holds one Markdown file per changed or new page, with a small header:
    #
    #   ---
    #   title: Commands
    #   date: 2026-12-02T12:00:00Z
    #   summary: Brought up to v0.9.7
    #   categories: Ravenfall            (optional; a new page needs them)
    #   aliases: Command list; Cmds      (optional: old names that lead here)
    #   ---
    #   the page's text
    #
    # Each file is a new revision by the Ravenfall Team after the page's Fandom history, so the history shows exactly
    # what was changed and when. Files are applied in name order (prefix them 01-, 02- for several passes on a page).
    if not os.path.isdir(UPDATES):
        return
    by_title = {p['title'].lower(): p for p in out_pages}
    for name in sorted(os.listdir(UPDATES)):
        if not name.endswith('.md'):
            continue
        text = open(os.path.join(UPDATES, name), encoding='utf-8').read().replace('\r\n', '\n')
        m = re.match(r'^---\n(.*?)\n---\n(.*)$', text, re.S)
        if not m:
            raise SystemExit('updates/' + name + ': no header')
        head = dict((k.strip(), v.strip()) for k, _, v in (l.partition(':') for l in m.group(1).split('\n') if ':' in l))
        body = m.group(2).strip() + '\n'
        title = norm_title(head['title'])
        cats = [norm_title(c) for c in re.split(r'[;,]', head.get('categories', '')) if c.strip()]
        page = by_title.get(title.lower())
        if page is None:
            if not cats:
                raise SystemExit('updates/' + name + ': a new page needs categories')
            page = {'title': title, 'slug': slug(title), 'categories': [], 'aliases': [], 'files': [], 'revisions': []}
            out_pages.append(page)
            by_title[title.lower()] = page
        if cats:
            page['categories'] = sorted(set(cats))
        if head.get('aliases'):
            page['aliases'] = sorted(set(page['aliases']) | {norm_title(a) for a in head['aliases'].split(';') if a.strip()})
        page['revisions'].append({
            'fandomId': 0,
            'timestamp': head.get('date', '2026-12-02T12:00:00Z'),
            'author': head.get('author', 'Ravenfall Team'),
            'summary': head.get('summary', ''),
            'markdown': body,
        })
        print('update', name, '->', title)


def main(src, dst):
    pages = read_dump(src)
    templates = {}
    for p in pages:
        if p['ns'] == 10 and p['revisions']:
            templates[norm_title(p['title'].split(':', 1)[1])] = p['revisions'][-1]['text']
    expander = Expander(templates)

    articles = [p for p in pages if p['ns'] in (0, 14) and not p['redirect'] and p['revisions']]
    aliases = {}
    for p in articles:
        aliases[norm_title(p['title']).lower()] = norm_title(p['title'])
    for p in pages:
        if p['redirect'] and p['ns'] == 0:
            aliases[norm_title(p['title']).lower()] = redirect_target(p)
    conv = Converter(aliases)

    # the categories articles are in, and the ones above them; Fandom's own (templates, images, maintenance) go
    used = set()
    for p in articles:
        if p['ns'] == 0:
            used |= {norm_title(c.split('|')[0]) for c in re.findall(r'\[\[Category:([^\]]+)\]\]', p['revisions'][-1]['text'])}
    used.discard('Ravenfall Wiki')
    used.discard('Community')
    articles = [p for p in articles if p['ns'] == 0 or norm_title(p['title'].split(':', 1)[1]) in used]
    articles += [p for p in pages if p['ns'] == 4 and not p['redirect'] and p['revisions']]

    out_pages = []
    all_files = set()
    for p in articles:
        title = norm_title(p['title'])
        revs = []
        cats = []
        files = set()
        for r in p['revisions']:
            expanded = expander.expand(r['text'], None, title.split(':', 1)[-1])
            f = set()
            md = conv.convert(expanded, f)
            if r is p['revisions'][-1]:
                cats = [norm_title(c.split('|')[0]) for c in re.findall(r'\[\[Category:([^\]]+)\]\]', expanded)]
                files = f
            revs.append({'fandomId': r['id'], 'timestamp': r['timestamp'], 'author': r['author'],
                         'summary': r['summary'], 'markdown': md})
        all_files |= files
        out_pages.append({
            'title': title,
            'slug': slug(title),
            # (Fandom's front page is kept with its history, but our wiki has a front page of its own: not listed)
            'categories': [] if title == SITENAME else sorted(set(c for c in cats if c in used)),
            # "Healing#healing": an old name, and the section of this page it leads to
            'aliases': sorted(norm_title(x['title']) + (('#' + anchor(redirect_target(x).partition('#')[2])) if '#' in redirect_target(x) else '')
                              for x in pages if x['redirect'] and x['ns'] == 0 and norm_title(x['redirect']) == title),
            'files': sorted(files),
            'revisions': revs,
        })
    # Fandom's menu (MediaWiki:Wiki-navigation) as it is: the website reads the same lines ("*", "**", "#|" for no
    # link, "Page|Label", %23 for #); wiki moderators keep editing it there
    for p in pages:
        if p['title'] == 'MediaWiki:Wiki-navigation' and p['revisions']:
            out_pages.append({
                'title': p['title'], 'slug': slug(p['title']), 'categories': [], 'aliases': [], 'files': [],
                'protection': 2, 'raw': True,
                'revisions': [{'fandomId': r['id'], 'timestamp': r['timestamp'], 'author': r['author'],
                               'summary': r['summary'], 'markdown': r['text']} for r in p['revisions']],
            })

    apply_updates(out_pages)

    uploads = {}
    for p in pages:
        if p['ns'] == 6 and p['revisions']:
            uploads[norm_title(p['title'].split(':', 1)[1])] = p['revisions'][0]['author']
    data = {
        'source': 'ravenfall.fandom.com (Fandom database dump, full history), CC BY-SA',
        'pages': out_pages,
        'files': [{'name': f, 'uploader': uploads.get(f, ''), 'shownAs': picture(f)} for f in sorted(all_files)],
    }
    with open(dst, 'w', encoding='utf-8', newline='\n') as fh:
        json.dump(data, fh, ensure_ascii=False, indent=1)
    print('pages', len(out_pages), 'revisions', sum(len(p['revisions']) for p in out_pages), 'files', len(all_files))


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
