"""Optional end-to-end tests against an isolated development API/DB.
Creates uniquely named fixtures and leaves them for inspection. No direct SQL.
Environment: STOCKFLOW_URL, STOCKFLOW_USERNAME, STOCKFLOW_PASSWORD.
Use trusted HTTPS (or localhost HTTP only). Never run against production.
"""
import os, json, uuid, urllib.request, urllib.error, urllib.parse
from concurrent.futures import ThreadPoolExecutor
from threading import Barrier

base = os.environ.get('STOCKFLOW_URL', 'http://localhost:5186').rstrip('/')
username = os.environ['STOCKFLOW_USERNAME']; password = os.environ['STOCKFLOW_PASSWORD']
if not base.startswith('https://') and urllib.parse.urlsplit(base).hostname not in ('localhost','127.0.0.1','::1'):
    raise RuntimeError('Use HTTPS or loopback for test credentials.')
run = uuid.uuid4().hex[:10]

def call(method, path, token=None, data=None, key=None, expect=(200,)):
    headers = {'Accept':'application/json'}
    if token: headers['Authorization'] = 'Bearer '+token
    if key: headers['Idempotency-Key'] = key
    if data is not None: headers['Content-Type']='application/json'
    req = urllib.request.Request(base+path, data=json.dumps(data).encode() if data is not None else None, headers=headers, method=method)
    try:
        with urllib.request.urlopen(req, timeout=40) as r: status, raw = r.status, r.read()
    except urllib.error.HTTPError as e: status, raw = e.code, e.read()
    if status not in expect: raise AssertionError(f'{method} {path}: HTTP {status}; expected {expect}')
    return status, json.loads(raw) if raw else None

def write(method, path, token, data=None, suffix=None, expect=(200,)):
    return call(method, path, token, data, run+'-'+(suffix or uuid.uuid4().hex), expect)

def field(obj, name):
    return next(v for k,v in obj.items() if k.lower()==name.lower())

def pid(obj): return field(obj,'publicId')
def login(u,p): return call('POST','/api/auth/login',data={'username':u,'password':p})[1]

def main():
    manager = login(username,password); token=manager['accessToken']
    city='T'+run; write('PUT','/api/catalog/cities',token,{'code':city,'name':'Integration '+run})
    def warehouse(label): return pid(write('POST','/api/catalog/warehouses',token,{'code':label+run,'name':label+run,'cityCode':city,'address':'Development fixture'})[1])
    a,b=warehouse('A'),warehouse('B')
    product=pid(write('POST','/api/catalog/products',token,{'sku':'SKU-'+run,'name':'Integration product'})[1])
    move={'warehousePublicId':a,'productPublicId':product,'movementType':'Inbound','quantity':100,'reason':'Integration fixture'}
    initial=write('POST','/api/inventory/movements',token,move,'initial')[1]
    replay=write('POST','/api/inventory/movements',token,move,'initial')[1]
    assert pid(initial)==pid(replay) and replay['replayed'] is True
    write('POST','/api/inventory/movements',token,{**move,'quantity':101},'initial',expect=(409,))
    def balance(w):
        rows=call('GET',f'/api/inventory?warehousePublicId={w}&productPublicId={product}',token)[1]
        return rows[0]
    row=balance(a); inventory=field(row,'inventoryPublicId'); assert row['onHandQuantity']==100
    barrier=Barrier(2)
    def reserve(i):
        barrier.wait(timeout=10)
        return write('POST','/api/reservations',token,{'inventoryPublicId':inventory,'orderReference':run+str(i),'quantity':70},'reserve-'+str(i),expect=(200,409))
    with ThreadPoolExecutor(max_workers=2) as pool: results=list(pool.map(reserve,[1,2]))
    assert sorted(s for s,_ in results)==[200,409]
    row=balance(a); assert (row['onHandQuantity'],row['reservedQuantity'],row['availableQuantity'])==(100,70,30)
    reservation=pid(next(v for s,v in results if s==200))
    write('POST',f'/api/reservations/{reservation}/resolve',token,{'resolution':'Cancelled'})
    assert balance(a)['availableQuantity']==100
    transfer=pid(write('POST','/api/transfers',token,{'sourceWarehousePublicId':a,'destinationWarehousePublicId':b,'items':[{'productPublicId':product,'quantity':40}]})[1])
    write('POST',f'/api/transfers/{transfer}/send',token)
    write('POST',f'/api/transfers/{transfer}/receive',token,{'productPublicId':product,'quantity':15})
    details=call('GET',f'/api/transfers/{transfer}',token)[1]
    assert details['transfer']['status']=='PartiallyReceived' and balance(b)['onHandQuantity']==15
    write('POST',f'/api/transfers/{transfer}/receive',token,{'productPublicId':product,'quantity':26},expect=(409,))
    assert balance(b)['onHandQuantity']==15
    write('POST',f'/api/transfers/{transfer}/receive',token,{'productPublicId':product,'quantity':25})
    assert balance(a)['onHandQuantity']==60 and balance(b)['onHandQuantity']==40
    assert call('GET',f'/api/transfers/{transfer}',token)[1]['transfer']['status']=='Received'
    viewer='viewer-'+run; pw='Test-'+uuid.uuid4().hex
    write('POST','/api/users',token,{'name':'Integration Viewer','username':viewer,'password':pw,'roleName':'Viewer'})
    v=login(viewer,pw); call('GET','/api/inventory',v['accessToken'])
    write('POST','/api/inventory/movements',v['accessToken'],move,expect=(403,))
    operator='operator-'+run; opid=pid(write('POST','/api/users',token,{'name':'Integration Operator','username':operator,'password':pw,'roleName':'Operator'})[1])
    write('PUT',f'/api/users/{opid}/warehouses/{a}',token,{'assigned':True})
    o=login(operator,pw)
    assert call('GET',f'/api/inventory?warehousePublicId={b}&productPublicId={product}',o['accessToken'])[1]==[]
    write('POST','/api/inventory/movements',o['accessToken'],{**move,'warehousePublicId':b},expect=(403,))
    second=login(viewer,pw)
    rotated=call('POST','/api/auth/refresh',data={'refreshToken':v['refreshToken']})[1]
    call('POST','/api/auth/refresh',data={'refreshToken':v['refreshToken']},expect=(401,))
    call('POST','/api/auth/refresh',data={'refreshToken':rotated['refreshToken']},expect=(401,))
    second=call('POST','/api/auth/refresh',data={'refreshToken':second['refreshToken']})[1]
    call('POST','/api/auth/logout',second['accessToken'],{'refreshToken':second['refreshToken']},expect=(204,))
    call('POST','/api/auth/refresh',data={'refreshToken':rotated['refreshToken']},expect=(401,))
    call('POST','/api/auth/refresh',data={'refreshToken':second['refreshToken']},expect=(401,))
    print('PASS: HTTP inventory, concurrency, idempotency, transfers, authorization and session rotation. Fixture:',run)

if __name__=='__main__': main()
