"""StockFlow end-to-end demo tests, Python 3 standard library only.
Local development API only. Creates uniquely named fixtures; no direct SQL.
"""
import argparse, getpass, json, os, re, sys, time, uuid
import urllib.request, urllib.error, urllib.parse
from concurrent.futures import ThreadPoolExecutor
from threading import Barrier

parser = argparse.ArgumentParser()
parser.add_argument('--url', default=os.getenv('STOCKFLOW_URL'))
args = parser.parse_args()
url = (args.url or input('Paste Swagger URL or API base URL: ')).strip()
u = urllib.parse.urlsplit(url)
if u.scheme not in ('http', 'https') or u.hostname not in ('localhost', '127.0.0.1', '::1') or u.username or u.password:
    sys.exit('Only a local HTTP/HTTPS development API is allowed.')
base = f'{u.scheme}://{u.netloc}'
password = getpass.getpass('Demo admin password: ')
run = uuid.uuid4().hex[:10]
passed = []
manager = None

def require(condition, message):
    if not condition: raise AssertionError(message)

def mark(label):
    passed.append(label)
    print(f'PASS {len(passed):02d}: {label}', flush=True)

def field(obj, name):
    return next(v for k, v in obj.items() if k.lower() == name.lower())

def pid(obj, size=6):
    value = field(obj, 'publicId')
    require(isinstance(value, str) and re.fullmatch(r'[0-9]{'+str(size)+r'}',value), f'Expected {size}-digit public ID')
    return value

def call(method, path, token=None, data=None, key=None, expected=200):
    headers = {'Accept': 'application/json'}
    if token: headers['Authorization'] = 'Bearer ' + token
    if key: headers['Idempotency-Key'] = key
    if data is not None: headers['Content-Type'] = 'application/json'
    req = urllib.request.Request(base+path, data=json.dumps(data).encode('utf-8') if data is not None else None, headers=headers, method=method)
    for attempt in range(2):
        try:
            with urllib.request.urlopen(req,timeout=40) as r: status, raw = r.status, r.read()
        except urllib.error.HTTPError as e: status, raw = e.code, e.read()
        if status == 429 and path in ('/api/auth/login','/api/auth/refresh') and attempt == 0:
            print('Auth rate limit: retrying after one minute.', flush=True); time.sleep(62); continue
        break
    try: body = json.loads(raw) if raw else None
    except ValueError: body = None
    allowed = (expected,) if isinstance(expected,int) else expected
    if status not in allowed:
        title = body.get('title','') if isinstance(body,dict) else ''
        raise AssertionError(f'{method} {path}: HTTP {status}; expected {allowed}. {title}')
    return status, body

def check(label, method, path, token=None, data=None, key=None, expected=200, verify=None):
    _, body = call(method,path,token,data,key,expected)
    if verify is not None: require(verify(body), f'{label}: response assertion failed')
    mark(label)
    return body

def write(label, method, path, data=None, *, token=None, suffix=None, expected=200, verify=None):
    return check(label,method,path,manager if token is None else token,data,run+'-'+(suffix or uuid.uuid4().hex),expected,verify)

def login(username, expected=200):
    return check('Login '+username,'POST','/api/auth/login',data={'username':username,'password':password},expected=expected)

def inventory(w,p,token=None):
    return call('GET',f'/api/inventory?warehousePublicId={w}&productPublicId={p}',manager if token is None else token)[1]

def balance(w,p,hand,reserved):
    rows=inventory(w,p)
    require(len(rows)==1,'Expected exactly one active inventory row')
    row=rows[0]
    require((row['onHandQuantity'],row['reservedQuantity'],row['availableQuantity'])==(hand,reserved,hand-reserved),f'Unexpected inventory balance at {w}')
    return row

def main():
    global manager
    check('Health','GET','/health',verify=lambda b:b['status']=='alive')
    check('Anonymous access denied','GET','/api/catalog',expected=401)
    check('Wrong credentials rejected','POST','/api/auth/login',data={'username':'admin','password':'wrong-demo-password'},expected=401)
    admin=login('admin'); manager=admin['accessToken']
    require(admin['role']=='InventoryManager' and re.fullmatch(r'[0-9]{9}',field(admin,'userPublicId')),'Manager role or ID invalid')
    check('Catalog readable','GET','/api/catalog',manager,verify=lambda b:all(k in b for k in ('cities','products','warehouses')))
    city='T'+run
    write('Create city','PUT','/api/catalog/cities',{'code':city,'name':'Test City '+run},verify=lambda b:field(b,'publicId')==city)
    write('Update city','PUT','/api/catalog/cities',{'code':city,'name':'Updated City '+run})
    def warehouse(label):
        body={'code':label+run,'name':'Test '+label,'cityCode':city,'address':'Local fixture','capacityM2':100}
        return pid(write('Create warehouse '+label,'POST','/api/catalog/warehouses',body)),body
    a,wa=warehouse('A'); b,wb=warehouse('B'); c,wc=warehouse('C')
    write('Update warehouse','PUT',f'/api/catalog/warehouses/{a}',{**wa,'name':'Updated A'})
    write('Disable empty warehouse','PATCH',f'/api/catalog/warehouses/{c}/active',{'isActive':False})
    write('Reactivate warehouse','PATCH',f'/api/catalog/warehouses/{c}/active',{'isActive':True})
    pbody={'sku':'SKU-'+run,'name':'Test Laptop','description':'Development fixture'}
    p=pid(write('Create product','POST','/api/catalog/products',pbody))
    write('Update product','PUT',f'/api/catalog/products/{p}',{**pbody,'name':'Updated Laptop'})
    spare=pid(write('Create spare product','POST','/api/catalog/products',{'sku':'SPARE-'+run,'name':'Spare'}))
    write('Disable empty product','PATCH',f'/api/catalog/products/{spare}/active',{'isActive':False})
    write('Reactivate product','PATCH',f'/api/catalog/products/{spare}/active',{'isActive':True})
    catalog=check('List updated catalog','GET','/api/catalog',manager)
    require(any(field(x,'publicId')==p and x['name']=='Updated Laptop' for x in catalog['products']),'Product update not visible')
    require(any(field(x,'publicId')==a and x['name']=='Updated A' for x in catalog['warehouses']),'Warehouse update not visible')
    move={'warehousePublicId':a,'productPublicId':p,'movementType':'Inbound','quantity':100,'reason':'Test inbound'}
    initial=write('Inbound 100','POST','/api/inventory/movements',move,suffix='inbound'); mid=pid(initial,9)
    write('Replay same inbound','POST','/api/inventory/movements',move,suffix='inbound',verify=lambda x:pid(x,9)==mid and x['replayed'] is True)
    write('Reject changed idempotency payload','POST','/api/inventory/movements',{**move,'quantity':101},suffix='inbound',expected=409)
    row=balance(a,p,100,0); inv=field(row,'inventoryPublicId'); require(re.fullmatch(r'[0-9]{6}',inv),'Invalid inventory ID'); mark('Inventory balance 100/0/100')
    check('Missing idempotency key','POST','/api/inventory/movements',manager,move,expected=400)
    check('Reject invalid pagination','GET','/api/inventory?pageSize=201',manager,expected=400)
    write('Reject zero quantity','POST','/api/inventory/movements',{**move,'quantity':0},expected=400)
    write('Cannot disable product with stock','PATCH',f'/api/catalog/products/{p}/active',{'isActive':False},expected=409)
    write('Cannot disable warehouse with stock','PATCH',f'/api/catalog/warehouses/{a}/active',{'isActive':False},expected=409)
    write('Cannot delete nonempty inventory','DELETE',f'/api/inventory/{inv}',expected=409)
    def reserve(q,suffix):
        return pid(write('Reserve '+str(q),'POST','/api/reservations',{'inventoryPublicId':inv,'orderReference':run+'-'+suffix,'quantity':q},suffix=suffix))
    r=reserve(30,'reserve30'); balance(a,p,100,30); mark('Reservation balance 100/30/70')
    write('Reject overselling','POST','/api/inventory/movements',{**move,'movementType':'Outbound','quantity':80},expected=409)
    check('List reservations','GET','/api/reservations?status=Reserved&pageSize=200',manager,verify=lambda rows:any(field(x,'publicId')==r for x in rows))
    write('Fulfill reservation','POST',f'/api/reservations/{r}/resolve',{'resolution':'Fulfilled'}); balance(a,p,70,0); mark('Fulfillment balance 70/0/70')
    write('Reject second resolution','POST',f'/api/reservations/{r}/resolve',{'resolution':'Cancelled'},expected=409)
    r2=reserve(10,'reserve10'); write('Cancel reservation','POST',f'/api/reservations/{r2}/resolve',{'resolution':'Cancelled'}); balance(a,p,70,0); mark('Cancellation releases stock')
    barrier=Barrier(2)
    def race(i):
        barrier.wait(timeout=10)
        return call('POST','/api/reservations',manager,{'inventoryPublicId':inv,'orderReference':run+'-race'+str(i),'quantity':60},run+'-race'+str(i),(200,409))
    with ThreadPoolExecutor(max_workers=2) as pool: results=list(pool.map(race,[1,2]))
    require(sorted(s for s,_ in results)==[200,409],'Concurrent reservations did not have one winner'); balance(a,p,70,60); mark('Concurrent reservations: one winner')
    winner=pid(next(x for s,x in results if s==200)); write('Release concurrent reservation','POST',f'/api/reservations/{winner}/resolve',{'resolution':'Cancelled'}); balance(a,p,70,0)
    tdata={'sourceWarehousePublicId':a,'destinationWarehousePublicId':b,'items':[{'productPublicId':p,'quantity':40}]}
    write('Reject same warehouse transfer','POST','/api/transfers',{**tdata,'destinationWarehousePublicId':a},expected=400)
    tc=pid(write('Create draft to cancel','POST','/api/transfers',tdata)); write('Cancel draft transfer','POST',f'/api/transfers/{tc}/cancel')
    check('Cancelled transfer status','GET',f'/api/transfers/{tc}',manager,verify=lambda x:x['transfer']['status']=='Cancelled')
    t=pid(write('Create transfer','POST','/api/transfers',tdata)); balance(a,p,70,0)
    write('Send transfer 40','POST',f'/api/transfers/{t}/send'); balance(a,p,30,0)
    write('Reject cancel after dispatch','POST',f'/api/transfers/{t}/cancel',expected=409)
    receive={'productPublicId':p,'quantity':25}
    write('Partial receipt 25','POST',f'/api/transfers/{t}/receive',receive,suffix='receipt25')
    write('Replay partial receipt','POST',f'/api/transfers/{t}/receive',receive,suffix='receipt25',verify=lambda x:x['replayed'] is True)
    balance(b,p,25,0)
    check('In-transit balance 15','GET',f'/api/transfers/{t}',manager,verify=lambda x:x['transfer']['status']=='PartiallyReceived' and x['items'][0]['outstandingQuantity']==15)
    write('Reject excess receipt','POST',f'/api/transfers/{t}/receive',{'productPublicId':p,'quantity':16},expected=409)
    write('Receive remaining 15','POST',f'/api/transfers/{t}/receive',{'productPublicId':p,'quantity':15})
    check('Completed transfer','GET',f'/api/transfers/{t}',manager,verify=lambda x:x['transfer']['status']=='Received' and x['items'][0]['outstandingQuantity']==0)
    balance(a,p,30,0); balance(b,p,40,0); mark('Final source/destination balances 30/40')
    check('Movement history','GET',f'/api/inventory/movements?productPublicId={p}&pageSize=200',manager,verify=lambda rows:len(rows)==5)
    tiny={**move,'warehousePublicId':c,'productPublicId':spare,'quantity':1}
    write('Spare inbound','POST','/api/inventory/movements',tiny); write('Spare outbound','POST','/api/inventory/movements',{**tiny,'movementType':'Outbound'})
    empty=field(balance(c,spare,0,0),'inventoryPublicId'); write('Soft delete empty inventory','DELETE',f'/api/inventory/{empty}'); require(inventory(c,spare)==[],'Deleted inventory still visible'); mark('Soft delete hidden from active list')
    operator='operator-'+run; viewer='viewer-'+run
    def create_user(role,username):
        return pid(write('Create '+role,'POST','/api/users',{'name':'Demo '+role,'username':username,'password':password,'roleName':role}),9)
    opid=create_user('Operator',operator); vid=create_user('Viewer',viewer)
    write('Assign operator to source','PUT',f'/api/users/{opid}/warehouses/{a}',{'assigned':True})
    o=login(operator); v=login(viewer); ot=o['accessToken']; vt=v['accessToken']
    require(len(inventory(a,p,ot))==1 and inventory(b,p,ot)==[],'Operator scope incorrect'); mark('Operator warehouse scope')
    require(len(inventory(b,p,vt))==1,'Viewer read access missing'); mark('Viewer read access')
    write('Viewer write forbidden','POST','/api/inventory/movements',move,token=vt,expected=403)
    write('Operator cannot write unassigned warehouse','POST','/api/inventory/movements',{**move,'warehousePublicId':b,'quantity':1},token=ot,expected=403)
    write('Operator cannot create catalog product','POST','/api/catalog/products',pbody,token=ot,expected=403)
    write('Operator write assigned warehouse','POST','/api/inventory/movements',{**move,'quantity':1},token=ot,suffix='operator-move')
    write('Remove operator assignment','PUT',f'/api/users/{opid}/warehouses/{a}',{'assigned':False})
    write('Reject replay after permission removal','POST','/api/inventory/movements',{**move,'quantity':1},token=ot,suffix='operator-move',expected=403)
    write('Restore operator assignment','PUT',f'/api/users/{opid}/warehouses/{a}',{'assigned':True})
    write('Operator outbound','POST','/api/inventory/movements',{**move,'movementType':'Outbound','quantity':1},token=ot); balance(a,p,30,0)
    second=login(viewer)
    rotated=check('Rotate refresh token','POST','/api/auth/refresh',data={'refreshToken':v['refreshToken']})
    check('Reject reuse of rotated token','POST','/api/auth/refresh',data={'refreshToken':v['refreshToken']},expected=401)
    check('Revoke compromised token family','POST','/api/auth/refresh',data={'refreshToken':rotated['refreshToken']},expected=401)
    # Verify another session by refreshing it successfully, then logout.
    second=check('Independent session still valid','POST','/api/auth/refresh',data={'refreshToken':second['refreshToken']})
    check('Logout independent session','POST','/api/auth/logout',second['accessToken'],{'refreshToken':second['refreshToken']},expected=204)
    check('Reject refresh after logout','POST','/api/auth/refresh',data={'refreshToken':second['refreshToken']},expected=401)
    write('Disable operator','PATCH',f'/api/users/{opid}/active',{'isActive':False})
    check('Disabled account cannot access API','GET','/api/catalog',ot,expected=403)
    write('Reactivate operator','PATCH',f'/api/users/{opid}/active',{'isActive':True})
    print(f'\nALL {len(passed)} CHECKS PASSED. Fixture: {run}')
    print(f'Demo users (same password as admin): {operator}, {viewer}')
    print('Source:',a,'Destination:',b,'Product:',p,'Transfer:',t)

if __name__=='__main__':
    try: main()
    except Exception as ex:
        print(f'\nSTOPPED after {len(passed)} successful checks. Fixture: {run}',file=sys.stderr)
        print(f'{type(ex).__name__}: {ex}',file=sys.stderr); sys.exit(1)
