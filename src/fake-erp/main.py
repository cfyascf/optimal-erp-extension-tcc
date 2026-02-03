import os
import time
import random
import sqlite3
from datetime import datetime
from typing import List, Optional
from fastapi import FastAPI, HTTPException
from faker import Faker
from pydantic import BaseModel

fake = Faker('pt_BR')
DB_FILE = os.getenv("DB_PATH", "fake_erp.db")

# -----------------------------------------------------------
# Models
# -----------------------------------------------------------
class ProductionOrder(BaseModel):
    OrderId: str
    Material: str
    BillOfMaterial: str
    ScheduledBasicStartTime: float
    Status: str
    CreatedAt: str
    LastChangedAt: str

class UpdateStatusRequest(BaseModel):
    OrderId: str
    NewStatus: str


# -----------------------------------------------------------
# Database Helpers
# -----------------------------------------------------------
def get_db_connection():
    conn = sqlite3.connect(DB_FILE)
    conn.row_factory = sqlite3.Row # Allows accessing columns by name
    return conn

def init_db():
    """Creates the table and indexes if they don't exist"""
    conn = get_db_connection()
    cursor = conn.cursor()
    
    # Create Table
    cursor.execute('''
        CREATE TABLE IF NOT EXISTS ProductionOrders (
            OrderId TEXT PRIMARY KEY,
            Material TEXT,
            BillOfMaterial TEXT,
            ScheduledBasicStartTime REAL,
            Status TEXT,
            CreatedAt TEXT,
            LastChangedAt TEXT
        )
    ''')
    
    # Create Index for performance on Delta Queries
    cursor.execute('CREATE INDEX IF NOT EXISTS idx_last_changed ON ProductionOrders (LastChangedAt)')
    
    conn.commit()
    conn.close()

def generate_mock_data(qty=100000): 
    conn = get_db_connection()
    cursor = conn.cursor()
    
    # Check if data already exists to avoid re-generating
    cursor.execute('SELECT count(*) FROM ProductionOrders')
    count = cursor.fetchone()[0]
    
    if count >= qty:
        print(f"✅ Database already has {count} records. Skipping generation.")
        conn.close()
        return

    print(f"🔄 Generating {qty} production orders (this might take a while)...")
    status_options = ['Pending', 'Confirmed', 'Released', 'Invoiced', 'Cancelled']
    
    batch_data = []
    for _ in range(qty):
        now_str = datetime.now().isoformat()
        batch_data.append((
            fake.uuid4()[:8].upper(),
            f"MAT-{fake.random_int(min=1000, max=9999)}",
            f"BOM-{fake.random_int(min=100, max=999)}",
            time.time() + random.uniform(3600, 86400),
            random.choice(status_options),
            now_str,
            now_str
        ))
    
    cursor.executemany('''
        INSERT INTO ProductionOrders VALUES (?,?,?,?,?,?,?)
    ''', batch_data)
    
    conn.commit()
    conn.close()
    print("✅ Data generation finished!")


# -----------------------------------------------------------
# App Startup
# -----------------------------------------------------------
app = FastAPI(
    title="Fake ERP OData API (SQLite)",
    description="Simulates an unstable ERP backed by SQLite.",
    version="1.2.0"
)

@app.on_event("startup")
async def startup_event():
    init_db()
    generate_mock_data(qty=50000) 


# -----------------------------------------------------------
# Endpoints
# -----------------------------------------------------------
@app.get("/")
def home():
    return {"message": "Fake ERP (SQLite) is running."}

@app.get("/erp/odata/ProductionOrder", response_model=List[ProductionOrder])
async def get_production_orders(
    skip: int = 0, 
    top: int = 100, 
    simulate_chaos: bool = True,
    modified_after: Optional[str] = None
):
    conn = get_db_connection()
    cursor = conn.cursor()

    # Simulates different latencies and eventual crashes/timeouts
    if simulate_chaos:
        latency = random.uniform(0.5, 2.0)
        time.sleep(latency)
        if random.randint(1, 100) <= 5:
            conn.close()
            raise HTTPException(status_code=500, detail="SAP Internal Error")

    query = "SELECT * FROM ProductionOrders"
    params = []
    
    if modified_after:
        query += " WHERE LastChangedAt > ?"
        params.append(modified_after)
    
    query += " ORDER BY LastChangedAt DESC LIMIT ? OFFSET ?"
    params.extend([top, skip])
    
    cursor.execute(query, params)
    rows = cursor.fetchall()
    conn.close()

    return [dict(row) for row in rows]

@app.post("/erp/simulate/update-status")
async def simulate_status_update(request: UpdateStatusRequest):
    conn = get_db_connection()
    cursor = conn.cursor()
    
    # Update logic
    new_timestamp = datetime.now().isoformat()
    cursor.execute('''
        UPDATE ProductionOrders 
        SET Status = ?, LastChangedAt = ? 
        WHERE OrderId = ?
    ''', (request.NewStatus, new_timestamp, request.OrderId))
    
    if cursor.rowcount == 0:
        conn.close()
        raise HTTPException(status_code=404, detail="Order not found")
        
    conn.commit()
    conn.close()
    return {"message": "Order updated", "OrderId": request.OrderId, "Timestamp": new_timestamp}

@app.post("/erp/simulate/create-order")
async def simulate_create_order():
    conn = get_db_connection()
    cursor = conn.cursor()
    
    now_str = datetime.now().isoformat()
    new_order = (
        fake.uuid4()[:8].upper(),
        f"MAT-{fake.random_int(min=1000, max=9999)}",
        f"BOM-{fake.random_int(min=100, max=999)}", 
        time.time(),
        "Pending",
        now_str,
        now_str
    )
    
    cursor.execute('INSERT INTO ProductionOrders VALUES (?,?,?,?,?,?,?)', new_order)
    conn.commit()
    conn.close()
    
    return {"message": "New order created", "OrderId": new_order[0]}