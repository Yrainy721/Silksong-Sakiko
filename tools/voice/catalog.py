"""Public catalog metadata only. Python 3.9+, no third party packages."""
import csv
import html.parser
import io
import json
import os
from collections import Counter
from datetime import datetime
from pathlib import Path
import re
import sys
import tempfile
import urllib.request
from urllib.error import HTTPError
from urllib.robotparser import RobotFileParser

HERE = Path(__file__).resolve().parent
HOST = 'https://haneoka.com'
PAGE = HOST + '/jp/zh-CN/characters/10/voices/'
JSON_PATH = re.compile(r'/entity-data/shared/[0-9a-f]{32,96}\.json')
FORM = ('编号', '条目', '顺序', '大类', '场景', '页面标注', '条目类型', '时长（毫秒）', '时长来源', 'V4 候选')
# Previous metadata check, 2026-12-27. Unavailable live duration is labelled,
# never counted as a fresh measurement. Only number, category and milliseconds.
HISTORY = {
    193: ('spring',6512),194: ('spring',4093),195: ('summer',5281),
    196: ('summer',4017),202: ('newYear',3988),203: ('valentine',4283),
    206: ('birthday',3942),208: ('birthday',5282),209: ('birthday',5007),
    210: ('birthday',5913)}
NAMES = {'豊川祥子':'祥子','若葉睦':'睦','三角初華':'初华','八幡海鈴':'海铃','祐天寺にゃむ':'若麦'}
LABELS = dict(normal='日常',realLiveBefore='演出前一天',realLiveDay='演出当天',login='登录',
    characterRankUp='角色成长',exchange='兑换',levelUp='升级',spring='春季',summer='夏季',
    autumn='秋季',winter='冬季',christmas='圣诞',newYear='新年',valentine='情人节',birthday='生日',
    awaken='觉醒',skillUp='提升技能',rankUp='升阶',gacha='招募',start='开场',
    gekisouCombo='激奏 · 连击',gekisouJust='激奏 · JUST',gekisouLuck='激奏 · LUCK',
    gekisouTop='激奏 · 榜首',clear='通关',fullCombo='全连',allPerfect='全完美',combo='连击',
    skill='技能',result='结算',resultSolo='个人结算',resultPair='双人结算',
    battleFirst='对战 · 第一',battleHigh='对战 · 前列',battleLow='对战 · 后列',
    spotEnter='到达地点',spotConversation='地点交谈',spotTap='触碰',titleBushimo='Bushimo',
    titleBushiroadGames='Bushiroad Games',titleFromTokyo='FromTokyo',titleBilibili='哔哩哔哩',titleApp='标题')
VOID = frozenset('area base br col embed hr img input link meta param source track wbr'.split())

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,*args,**kwargs):
        return None

AGENT = 'SakikoVoiceCatalog/1.0'

def public_robots():
    # Respect the host's published crawler directives on every manual update.
    request=urllib.request.Request(HOST+'/robots.txt',headers={'Accept':'text/plain','User-Agent':AGENT})
    try:
        with urllib.request.build_opener(NoRedirect).open(request,timeout=12) as response:
            raw=response.read(512001)
            if len(raw)>512000 or response.headers.get_content_type()!='text/plain':
                raise ValueError('无法核对网站的抓取规则，保留原目录')
    except HTTPError as error:
        if error.code not in (404,410):raise
        raw=b''
    rules=RobotFileParser()
    rules.parse(raw.decode('utf-8-sig').splitlines())
    return rules

def page_text(url,rules):
    if not rules.can_fetch(AGENT,url):
        raise ValueError('此页面不允许自动访问，已停止更新')
    is_page=url==PAGE
    if not is_page and not (url.startswith(HOST+'/') and JSON_PATH.fullmatch(url[len(HOST):])):
        raise ValueError('只允许指定角色的目录页及其公开的页面信息')
    accept = 'text/html' if is_page else 'application/json'
    request=urllib.request.Request(url,headers={'Accept':accept,'User-Agent':AGENT,
                                                'Accept-Encoding':'identity'})
    with urllib.request.build_opener(NoRedirect).open(request,timeout=18) as response:
        if response.getcode()!=200 or response.headers.get_content_type()!=accept:
            raise ValueError('返回的页面类型不匹配')
        body=response.read(8_000_001)
        if len(body)>8_000_000:
            raise ValueError('页面超出大小限制')
        return body.decode('utf-8-sig')

def speaker(text):
    # The label for some map rows contains multiple names. Do not assume
    # they are isolated voices or that everybody named is heard in the audio.
    compact=''.join(text.split())
    positions=sorted((compact.find(k),n) for k,n in NAMES.items() if k in compact)
    return '、'.join(n for _,n in positions) or '未识别'

class PublicIndex(html.parser.HTMLParser):
    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.stack=[]
        self.root=0
        self.capture=None
        self.part=''
        self.group=''
        self.kind=''
        self.entries=[]
        self.summary=[]
        self.extra=''
        self.active=None

    def handle_starttag(self,tag,attributes):
        a=dict(attributes)
        if tag=='script' and a.get('id')=='catalog-page-characters-10':
            self.extra=a.get('data-src','')
        if tag in VOID:
            return
        self.stack.append(tag)
        classes=(a.get('class') or '').split()
        if 'character-voices' in classes:
            self.root=len(self.stack)
        if not self.root:
            return
        if 'md-accordion__label' in classes or 'md-accordion__metadata' in classes or 'dialogue-row__speaker' in classes:
            self.capture=(len(self.stack),'speaker' if 'dialogue-row__speaker' in classes else
                          'label' if 'md-accordion__label' in classes else 'size')
            self.part=''
        elif 'voice-subgroup' in classes:
            self.kind=a.get('data-voice-kind','')
        elif 'voice-entry' in classes:
            if not self.group or not self.kind or self.active is not None:
                raise ValueError('无法确认分组，已保留旧目录')
            self.entries.append(dict(group=self.group,kind=self.kind,key=a.get('data-voice-key',''),people=[],
                                     line_count=0))
            self.active=len(self.stack)
        elif 'voice-line' in classes:
            if not self.active:
                raise ValueError('页面中出现未分组的语音行')
            self.entries[-1]['line_count']+=1

    def handle_startendtag(self,tag,attrs):
        if tag not in VOID:
            self.handle_starttag(tag,attrs)
            self.handle_endtag(tag)

    def handle_data(self,text):
        if self.capture:
            self.part+=text

    def handle_endtag(self,tag):
        if tag in VOID or tag not in self.stack:
            return
        while self.stack:
            depth=len(self.stack)
            if self.capture and self.capture[0]==depth:
                typ=self.capture[1]
                value=' '.join(self.part.split())
                if typ=='label':
                    self.group=value
                elif typ=='size':
                    if not value.isdecimal():raise ValueError('页面分组数量无法识别')
                    self.summary.append((self.group,int(value)))
                elif self.active:
                    self.entries[-1]['people'].append(speaker(value))
                self.capture=None
            if self.active==depth:self.active=None
            if self.root==depth:self.root=0
            if self.stack.pop()==tag:break

    def validate(self):
        seen=Counter(x['group'] for x in self.entries)
        if self.active is not None or self.root or not self.entries:
            raise ValueError('目录内容不完整，停止更新')
        if not self.summary or seen!=dict(self.summary) or len(self.entries)!=sum(c for _,c in self.summary):
            raise ValueError('目录小计与网页标注不一致，停止更新')
        for x in self.entries:
            if not x['key'] or not x['people'] or len(x['people'])!=x['line_count']:
                raise ValueError('对话中的发言人和行数不匹配，停止更新')
        if len(set(x['key'] for x in self.entries))!=len(self.entries):
            raise ValueError('页面条目重复，停止更新')

def clock_data(raw,entries):
    # Only the duration of each row is retained. No scripts from the site run.
    model=json.loads(raw)
    table=model.get('\0page-data',[])
    def resolve(d):
        if isinstance(d,dict) and list(d)==['\0']:
            return table[d['\0']]
        return d
    values=resolve(model.get('value',model))
    if str(values['id'])!='10':raise ValueError('页面角色不匹配')
    lookup=resolve(resolve(resolve(values['aux'])['voices'])['entries'])
    result={}
    for item in entries:
        key=item['key']
        entry=resolve(lookup.get(key))
        if not entry:continue
        lines=resolve(entry.get('lines')) or [entry]
        if len(lines)!=len(item['people']):continue
        for seq,part in enumerate(lines):
            meta=resolve(resolve(part).get('sound')) or {}
            val=meta.get('durationMs')
            if type(val)==int and 0<val<=3600000:
                result[key,seq]=val
    return result

def collect():
    page=PublicIndex()
    rules=public_robots()
    page.feed(page_text(PAGE,rules))
    page.close()
    page.validate()
    durations={}
    if JSON_PATH.fullmatch(page.extra) and rules.can_fetch(AGENT,HOST+page.extra):
        try:
            durations=clock_data(page_text(HOST+page.extra,rules),page.entries)
        except (TypeError,KeyError,ValueError,IndexError,OSError) as exc:
            print('网页时长暂不可用。',type(exc).__name__)
    # If a formerly working metadata endpoint stops returning durations,
    # keep the last usable index instead of replacing it with blank columns.
    if not durations and (HERE/'全部语音目录.csv').exists():
        raise ValueError('本次缺少全部时长信息，已保留旧目录')
    rows=[]
    for n,item in enumerate(page.entries,1):
        people=item['people']
        duo=len(people)==2 and set(people)=={'睦','祥子'}
        category=('祥睦对答' if duo else '双人对答' if len(people)==2 else
                  '多人对话' if len(people)>2 else '多人标注' if '、' in people[0] else
                  '祥子单条' if people==['祥子'] else '其他')
        first=''
        if duo and item['kind']=='skill':
            if people[0]=='祥子':first='S'
            if people[0]=='睦':first='R'
        group=item['group']
        scene=LABELS.get(item['kind'],'其他')
        if len(people)==2 and item['kind'] in ('combo','skill'):scene='双人'+scene
        for seq,label in enumerate(people,1):
            ms=durations.get((item['key'],seq-1))
            source='本次页面' if ms else '未标注'
            if not ms and people==['祥子']:
                key=re.fullmatch(r'talk:(\d+):intl-jp',item['key'])
                old=HISTORY.get(int(key[1])) if key else None
                if old and old[0]==item['kind']:
                    ms=old[1]
                    source='旧记录参考'
            rows.append([f'V{n:03}-{seq:02}',n,seq,group,scene,label,category,ms,source,
                         first+str(seq) if first else ''])
    return rows

def safe_field(x):
    if isinstance(x,str) and x.lstrip().startswith(('=','-','+','@')):return "'"+x
    return x

def csv_bytes(rows):
    out=io.StringIO(newline='')
    writer=csv.writer(out)
    writer.writerow(FORM)
    writer.writerows([[safe_field(x) for x in row] for row in rows])
    return out.getvalue().encode('utf-8-sig')

def save(rows):
    now=datetime.now().strftime('%Y-%m-%d %H:%M')
    template=(HERE/'catalog.tpl').read_text('utf-8-sig')
    if template.count('__DATA__')!=1:raise ValueError('缺少目录模板')
    blob=json.dumps({'time':now,'rows':rows,'header':FORM},ensure_ascii=False,separators=(',',':'))
    blob=blob.replace('<','\\u003c').replace('>','\\u003e').replace('&','\\u0026')
    display=template.replace('__DATA__',blob)
    pairs=[r for r in rows if r[6]=='祥睦对答']
    files={'全部语音目录.csv':csv_bytes(rows),'祥睦对答.csv':csv_bytes(pairs),
           '打开目录.html':display.encode('utf8')}
    staging=[]
    previous={}
    replaced=[]
    try:
        for name,data in files.items():
            dest=HERE/name
            if dest.is_symlink():raise ValueError('输出文件是一个链接，请检查目录')
            previous[dest]=dest.read_bytes() if dest.is_file() else None
            with tempfile.NamedTemporaryFile(dir=HERE,delete=False) as tmp:
                staging.append((Path(tmp.name),dest))
                tmp.write(data)
        for file,dest in staging:
            os.replace(str(file),str(dest))
            replaced.append(dest)
    except Exception:
        for dest in reversed(replaced):
            if previous[dest] is not None:dest.write_bytes(previous[dest])
            else:dest.unlink(missing_ok=True)
        raise
    finally:
        for file,_ in staging:file.unlink(missing_ok=True)
    print(f'网页条目 {rows[-1][1]}  语音行 {len(rows)}  祥子单人标注 {sum(r[5]=="祥子" for r in rows)}  祥睦对答 {len(pairs)//2} 组')
    print('时长',dict(Counter(r[8] for r in rows)))
    print('只保存目录，不含音频。',HERE/'打开目录.html')

if __name__=='__main__':
    try:
        rows=collect()
        save(rows)
    except Exception as exc:
        print('未完成更新。请检查网络、网页格式，或关闭已打开的 CSV。',type(exc).__name__,str(exc)[:160],file=sys.stderr)
        sys.exit(1)
