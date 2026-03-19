# ITEQ Solutions ERP — Remaining Implementation Roadmap
## Phase 2: Full Feature Completion & Enhancement

**Status**: Phase 1 (UI Redesign) ✅ COMPLETE
**Status**: Phase 2 (Feature Implementation) 🔄 IN PLANNING
**Overall Progress**: 40% (UI done, Features pending)

---

## PHASE 2A: PLACEHOLDER MODULE IMPLEMENTATION

### Priority 1: Warehouse & Logistics Operations (5 Modules)
**Timeline**: 4-6 weeks | **Effort**: HIGH | **Impact**: CRITICAL

#### 1.1 Warehouse Management Module
**Navigation Key**: `warehouse`
**Current State**: Placeholder view
**Requirements**:
- [ ] Multi-warehouse location management (Thika HQ, regional depots)
- [ ] Warehouse assignment to inventory items
- [ ] Storage bin/location tracking
- [ ] Warehouse capacity monitoring
- [ ] Stock consolidation between warehouses
- [ ] Physical inventory count worksheets

**UI Considerations**:
- Warehouse selector dropdown (critical for branch operations)
- Location-based stock view
- Capacity utilization charts
- Transfer queue visualization

**Database Changes**:
- `Warehouses` table (if not exists)
- `InventoryLocation` table (warehouse + bin mapping)
- `StockTransferQueue` table

**API Endpoints Needed**:
- GET /warehouses
- GET /warehouses/{id}/inventory
- POST /warehouses/{id}/inventory-count
- POST /stock-transfer (warehouse to warehouse)

**Success Criteria**:
- ✅ All warehouses in system can be managed
- ✅ Stock visibility by location
- ✅ Inter-warehouse transfers tracked
- ✅ Physical counts reconciled

---

#### 1.2 Deliveries & Dispatch Module
**Navigation Key**: `deliveries`
**Current State**: Placeholder view
**Requirements**:
- [ ] Delivery order creation from sales orders
- [ ] Route optimization (origin warehouse → customer locations)
- [ ] Driver assignment
- [ ] Vehicle tracking (GPS if available)
- [ ] Delivery confirmation (proof of delivery)
- [ ] Return goods tracking
- [ ] Delivery performance metrics

**UI Considerations**:
- Map view of delivery routes
- Delivery manifest printing
- Mobile-friendly delivery confirmation form
- Real-time delivery status dashboard

**Database Changes**:
- `Deliveries` table
- `DeliveryLineItems` table
- `DeliveryDocuments` table (proof of delivery)
- `DriverAssignments` table

**API Endpoints Needed**:
- GET /deliveries?status=pending|in-transit|delivered
- POST /deliveries/{id}/confirm
- GET /deliveries/{id}/route
- POST /deliveries/{id}/document (upload POD)

**Integration Points**:
- From Sales & POS module (sales orders)
- To Warehouse & Logistics (stock allocation)
- To Financial (delivery completion triggers AR)

**Success Criteria**:
- ✅ Deliveries created from orders
- ✅ Routes visible to dispatch team
- ✅ Proof of delivery captured
- ✅ Delivery history audited

---

#### 1.3 Dispatch Management
**Navigation Key**: `dispatch`
**Current State**: Placeholder view
**Requirements**:
- [ ] Daily dispatch schedule creation
- [ ] Vehicle/driver availability management
- [ ] Route planning optimization
- [ ] Load optimization (maximize items per trip)
- [ ] Delivery order sequencing
- [ ] Real-time dispatch monitoring
- [ ] Performance KPIs (items/trip, on-time %, delivery success %)

**UI Considerations**:
- Dispatch dashboard (orders ready → assigned → in-transit)
- Vehicle utilization gauge
- Route map with stops
- Driver communication alerts

**Database Changes**:
- `DispatchSchedules` table
- `VehicleAssignments` table
- `DispatchMetrics` table (daily KPI tracking)

**API Endpoints Needed**:
- POST /dispatch/schedule (create daily dispatch plan)
- PUT /dispatch/{id}/assign-driver
- PUT /dispatch/{id}/assign-vehicle
- GET /dispatch/metrics?date=YYYY-MM-DD

**Success Criteria**:
- ✅ Daily dispatch plan created by 6am
- ✅ All ready orders dispatched within SLA
- ✅ Metrics show 95%+ on-time delivery
- ✅ Vehicle utilization >80%

---

#### 1.4 Stock Ledger Module
**Navigation Key**: `stockledger`
**Current State**: Placeholder view
**Requirements**:
- [ ] Transaction-level stock history (all movements)
- [ ] Stock in/out reason codes (sales, returns, adjustments, transfers, waste)
- [ ] Cost basis tracking (FIFO/LIFO valuation)
- [ ] Variance investigation (expected vs. physical)
- [ ] ABC analysis by item
- [ ] Slow-moving inventory identification

**UI Considerations**:
- Filterable transaction list (date, item, warehouse, type)
- Stock balance at any point in time
- Variance report
- ABC categorization view

**Database Changes**:
- `StockLedger` table (detailed transaction log)
- `StockMovementReasons` table (master data)
- `StockVarianceReport` table (periodic reconciliation)

**API Endpoints Needed**:
- GET /stock-ledger?item={sku}&warehouse={id}&date-range={start-end}
- GET /stock-ledger/{id}/variance
- POST /stock-ledger/abc-analysis

**Success Criteria**:
- ✅ 100% stock audit trail available
- ✅ Variances <2% of stock value
- ✅ ABC analysis guides purchasing

---

#### 1.5 Stock Transfers Module
**Navigation Key**: `transfers`
**Current State**: Placeholder view
**Requirements**:
- [ ] Inter-warehouse transfer order creation
- [ ] Transfer request approval workflow
- [ ] Goods in transit tracking
- [ ] Transfer completion & verification
- [ ] Transfer history & reversals (if needed)
- [ ] Transfer cost allocation (freight)

**UI Considerations**:
- Create transfer form (from warehouse → to warehouse)
- In-transit orders view
- Goods received confirmation
- Transfer history with cost analysis

**Database Changes**:
- `StockTransfers` table
- `StockTransferLineItems` table
- `TransferApprovals` table (workflow)

**API Endpoints Needed**:
- POST /stock-transfers (create transfer)
- PUT /stock-transfers/{id}/approve
- PUT /stock-transfers/{id}/confirm-receipt
- GET /stock-transfers?status=pending|in-transit|received

**Success Criteria**:
- ✅ Transfers logged and tracked
- ✅ Stock updated when received
- ✅ No stock "lost in transit"

---

### Priority 2: Customer Service & Support (3 Modules)
**Timeline**: 3-4 weeks | **Effort**: MEDIUM | **Impact**: HIGH

#### 2.1 Customer Statements Module
**Navigation Key**: `customerstatements`
**Current State**: Placeholder view
**Requirements**:
- [ ] A/R balance by customer (open/aged receivables)
- [ ] Transaction detail (invoices, payments, credits)
- [ ] Payment status tracking (due, overdue, paid)
- [ ] Statement generation (email-ready PDF)
- [ ] Collections notes
- [ ] Credit limit management

**UI Considerations**:
- Customer selector → statement view
- Aging bucket summary (0-30, 31-60, 61-90, 90+ days)
- Payment history timeline
- Collections action log

**Database Changes**:
- Leverage existing AR tables; add `CollectionsNotes` table

**API Endpoints Needed**:
- GET /customers/{id}/ar-balance
- GET /customers/{id}/transactions?date-range={start-end}
- GET /customers/{id}/statement (PDF generation)
- POST /customers/{id}/collections-note

**Success Criteria**:
- ✅ AR balance visible per customer
- ✅ Aging analysis available
- ✅ Collection team can track actions

---

#### 2.2 After-Sales Service Module
**Navigation Key**: `aftersales`
**Current State**: Placeholder view
**Requirements**:
- [ ] Service ticket creation (product issues, returns, warranty claims)
- [ ] Ticket assignment to service team
- [ ] Service history per customer/product
- [ ] Warranty coverage validation
- [ ] Resolution tracking & closure
- [ ] Customer satisfaction feedback (post-resolution survey)
- [ ] SLA monitoring (response time, resolution time)

**UI Considerations**:
- Service ticket entry form (product, issue description, urgency)
- Ticket queue dashboard (assigned, in-progress, resolved)
- Knowledge base integration (troubleshooting steps)
- Satisfaction survey results

**Database Changes**:
- `ServiceTickets` table
- `ServiceNotes` table
- `WarrantyRegistry` table (product-level warranty tracking)
- `CustomerSatisfactionSurvey` table

**API Endpoints Needed**:
- POST /service-tickets (create)
- PUT /service-tickets/{id}/assign
- PUT /service-tickets/{id}/close
- GET /service-tickets?status=open|in-progress|resolved
- POST /service-tickets/{id}/survey

**Integration Points**:
- From Customers (customer lookup)
- From Inventory (product history)
- To Financial (warranty cost tracking)

**Success Criteria**:
- ✅ <24hr response time to service requests
- ✅ 95%+ issue resolution rate
- ✅ Customer satisfaction score >4.0/5.0

---

#### 2.3 Support Notes / CRM Module
**Navigation Key**: `supportnotes`
**Current State**: Placeholder view
**Requirements**:
- [ ] Customer interaction log (phone, email, visit notes)
- [ ] Issue tracking and resolution history
- [ ] Follow-up reminders
- [ ] Escalation workflow
- [ ] Internal customer insights (VIP, high-value, at-risk)
- [ ] Communication history timeline

**UI Considerations**:
- Customer profile card (quick summary)
- Chronological note timeline
- Follow-up task list
- Customer risk/value indicators

**Database Changes**:
- `CustomerNotes` table
- `CustomerFollowUpTasks` table
- `CustomerSegmentation` table (VIP, at-risk, etc.)

**API Endpoints Needed**:
- POST /customers/{id}/notes (add support note)
- GET /customers/{id}/notes (timeline)
- POST /customers/{id}/follow-up-task
- GET /customers/{id}/insights

**Success Criteria**:
- ✅ Complete customer interaction history visible
- ✅ No follow-ups missed
- ✅ Staff can identify VIP customers

---

### Priority 3: Inventory Enhancement (2 Modules)
**Timeline**: 2-3 weeks | **Effort**: MEDIUM | **Impact**: MEDIUM

#### 3.1 Stock Adjustments Module
**Navigation Key**: `stockadjust`
**Current State**: Placeholder view
**Requirements**:
- [ ] Adjustment reason tracking (damage, shrinkage, count variance, obsolescence)
- [ ] Stock increase/decrease entry
- [ ] Approval workflow (manager sign-off for large adjustments)
- [ ] Adjustment reason reporting (identify loss patterns)
- [ ] Cost impact calculation (COGS adjustment)

**UI Considerations**:
- Item selector + quantity adjustment input
- Reason dropdown (predefined + notes)
- Cost impact preview
- Batch adjustment support

**Database Changes**:
- `StockAdjustments` table
- `AdjustmentReasons` master table

**API Endpoints Needed**:
- POST /inventory/{sku}/adjust (create adjustment)
- PUT /inventory-adjustments/{id}/approve
- GET /inventory-adjustments/by-reason (analysis)

**Success Criteria**:
- ✅ All stock changes traceable to reason
- ✅ <5% shrinkage target maintained

---

#### 3.2 Reorder Levels Module
**Navigation Key**: `reorderlevels`
**Current State**: Placeholder view
**Requirements**:
- [ ] Minimum stock level (reorder point) by item
- [ ] Economic order quantity (EOQ) calculation
- [ ] Automatic reorder alert generation
- [ ] Seasonal adjustment (peak vs. off-season)
- [ ] Supplier lead time factoring
- [ ] Safety stock calculation

**UI Considerations**:
- Item master form (add reorder level fields)
- Low stock alert dashboard
- Auto-reorder recommendation report
- Reorder history & effectiveness analysis

**Database Changes**:
- Add `ReorderLevel`, `EconomicOrderQty`, `SafetyStock` to Inventory table

**API Endpoints Needed**:
- PUT /inventory/{sku}/reorder-settings
- GET /inventory/low-stock-alerts
- GET /inventory/reorder-recommendations

**Success Criteria**:
- ✅ Stock-outs reduced to <1% occurrence
- ✅ Excess inventory reduced by 20%

---

## PHASE 2B: BACKEND INTEGRATION

### Priority 1: Dashboard Analytics & Widgets
**Timeline**: 2-3 weeks | **Effort**: MEDIUM | **Impact**: CRITICAL

**Current State**: Dashboard UI ready; backend hooks missing

**Widgets to Wire**:

#### Today's Sales Widget
```
Backend API: GET /dashboard/today-sales
Returns: { totalAmount: decimal, itemCount: int, transactionCount: int }
Refresh: Every 5 minutes
Display: Card with amount, trend indicator
```

#### Open Customer Orders Widget
```
Backend API: GET /dashboard/open-orders
Returns: [{ orderId, customerId, amount, daysOld, status }]
Refresh: Every 10 minutes
Display: Count badge + list of oldest orders
```

#### Purchase Orders Pending Widget
```
Backend API: GET /dashboard/pending-po
Returns: [{ poId, vendorId, amount, daysOld }]
Refresh: Every 10 minutes
Display: Count badge + critical vendors highlighted
```

#### Low Stock Alerts Widget
```
Backend API: GET /dashboard/low-stock-alerts
Returns: [{ sku, itemName, currentQty, reorderLevel, warehouseId }]
Refresh: Every 15 minutes
Display: List ordered by "days until stockout"
```

#### Top Selling Categories Widget
```
Backend API: GET /dashboard/top-categories?period=today|week|month
Returns: [{ category, itemCount, salesAmount, percentOfTotal }]
Refresh: Every hour
Display: Bar chart (Auto Lubricants vs. Stationery vs. Motorcycle)
```

#### Deliveries Out Today Widget
```
Backend API: GET /dashboard/deliveries-today
Returns: { totalCount, onTimeCount, delayedCount, completedCount }
Refresh: Every 5 minutes
Display: Progress gauge + status breakdown
```

#### Warehouse Activity Snapshot Widget
```
Backend API: GET /dashboard/warehouse-activity
Returns: { receivedToday, dispatchedToday, transfersInProgress }
Refresh: Every 10 minutes
Display: Mini cards with counts
```

**Implementation Tasks**:
- [ ] Create dashboard controller endpoints
- [ ] Add caching layer (Redis) for performance
- [ ] Implement real-time notifications (SignalR for critical alerts)
- [ ] Wire UI XAML to API calls (ViewModel binding)
- [ ] Test dashboard refresh rates
- [ ] Monitor API response times (<200ms target)

---

### Priority 2: Quick Find / Universal Search
**Timeline**: 2 weeks | **Effort**: MEDIUM | **Impact**: HIGH

**Current State**: Search input UI ready; backend missing

**Search Targets**:
- Customers (by name, code, contact)
- Items/Products (by SKU, barcode, name)
- Sales Orders (by order #, date range)
- Purchase Orders (by PO #, vendor)
- Vendors/Suppliers (by name, code)
- Deliveries (by delivery #, tracking)
- Invoices (by invoice #, customer)

**Implementation**:
```csharp
// Backend endpoint
GET /search?q={query}&type=all|customers|items|orders|po|vendors|deliveries|invoices

// Request from UI (XAML)
TextBox TextChanged event → throttle (300ms) → call API

// Response format
{
  results: [
    { type: "customer", id: 123, name: "ABC Ltd", code: "CUST001", match: "ABC" },
    { type: "item", id: 456, name: "Castrol Oil 1L", sku: "CASTROL-1L", match: "1L" },
    ...
  ]
}

// UI Navigation
Click search result → Navigate(entityType + id)
```

**Tasks**:
- [ ] Full-text search index on customer names, item SKUs, order numbers
- [ ] Fuzzy matching (handle typos)
- [ ] Search result ranking (exact matches first)
- [ ] Search history for recently viewed items
- [ ] Keyboard shortcut (Ctrl+F focus search)

---

### Priority 3: Reporting Data Feeds
**Timeline**: 3 weeks | **Effort**: HIGH | **Impact**: MEDIUM

**Reports to Wire**:
1. Sales Summary (today, week, month, YTD)
2. Inventory Valuation (by category, warehouse)
3. Category Performance (Lubricants vs. Stationery vs. Motorcycle)
4. Purchase Summary (by vendor, category)
5. Delivery Summary (on-time %, cost, volume)
6. Customer Performance (top customers, payment trends)

**Implementation Pattern**:
```csharp
// Backend endpoint example
GET /reports/sales-summary?startDate=2026-03-01&endDate=2026-03-08

// Response
{
  totalSales: decimal,
  transactionCount: int,
  averageTicket: decimal,
  byCategory: [
    { category: "Lubricants", amount: decimal, pct: decimal },
    ...
  ],
  byPaymentType: [
    { type: "Cash", amount: decimal },
    { type: "Credit", amount: decimal },
    ...
  ]
}
```

**Tasks**:
- [ ] Build report data warehouse (or materialized views)
- [ ] Create stored procedures for complex aggregations
- [ ] Implement date range filtering
- [ ] Add export to Excel (XLSX format)
- [ ] Schedule overnight report generation
- [ ] Cache reports (updated 6am daily)

---

## PHASE 2C: USER TESTING & TRAINING

### Timeline: 2-3 weeks (concurrent with Phase 2A & 2B)
**Effort**: MEDIUM | **Impact**: HIGH

#### Testing Tasks
- [ ] **UAT with warehouse team** (dispatch, deliveries, stock transfers)
  - Feedback session: Week 1
  - Bug fixes: Week 2
  - Sign-off: Week 3

- [ ] **UAT with customer service team** (support tickets, statements, notes)
  - Feedback session: Week 1
  - Bug fixes: Week 2
  - Sign-off: Week 3

- [ ] **UAT with inventory team** (stock adjustments, reorder levels, ledger)
  - Feedback session: Week 1
  - Refinement: Week 2
  - Sign-off: Week 3

- [ ] **Performance testing** (load testing for multi-location access)
  - Simulate 50+ concurrent users
  - Validate API response times <500ms
  - Check database query performance

#### Training Materials
- [ ] User guide (PDF) — navigation, workflows, common tasks
- [ ] Video tutorials (5-10 min per workflow)
- [ ] Quick reference cards (laminated, desk-side)
- [ ] Administrator manual (system config, user management)
- [ ] Support contact info & escalation process

#### Training Schedule
```
Week 1: Management briefing (vision, benefits, timeline)
Week 2: Hands-on training (2-hour sessions per department)
Week 3: Train-the-trainer (super-users become internal support)
Week 4: Go-live support (24/7 first week, then 8-5)
```

---

## PHASE 2D: ENHANCEMENT OPPORTUNITIES

### Enhancement 1: Multi-Location / Branch Management
**Timeline**: 4 weeks (after Phase 2A complete)
**Effort**: HIGH | **Impact**: HIGH

**Requirements**:
- [ ] Branch/warehouse selector in header
- [ ] Inter-branch stock visibility
- [ ] Centralized reporting (HQ) + branch-level views
- [ ] Branch-specific pricing
- [ ] Consolidated A/R across branches
- [ ] Branch performance metrics

**Files to Modify**:
- ShellView.xaml (add branch selector dropdown)
- Navigation (filter all views by selected branch)
- Reports (add branch dimension)

---

### Enhancement 2: Mobile App (Warehouse Staff)
**Timeline**: 6-8 weeks (Phase 3)
**Effort**: VERY HIGH | **Impact**: MEDIUM

**Scope**:
- Receiving/goods acceptance (barcode scan)
- Wave picking (digital picking lists)
- Delivery confirmation (barcode scan + signature)
- Inventory count (barcode entry)
- Stock transfer verification

**Technology**: .NET MAUI (cross-platform iOS/Android)

---

### Enhancement 3: Dashboard Customization by Role
**Timeline**: 2 weeks (Phase 2D)
**Effort**: MEDIUM | **Impact**: MEDIUM

**Concept**:
- Sales Manager Dashboard: Sales metrics, top customers, order pipeline
- Inventory Manager Dashboard: Stock levels, reorder alerts, turnover
- Warehouse Manager Dashboard: Dispatch, deliveries, warehouse activity
- Finance Dashboard: A/R aging, P/L, cash flow

**Implementation**:
- Dashboard template per role
- User can customize (add/remove/arrange widgets)
- Persisted to user preferences

---

### Enhancement 4: Keyboard Shortcut Cheat Sheet
**Timeline**: 1 week (Phase 2D)
**Effort**: LOW | **Impact**: MEDIUM

**Shortcuts to Document**:
```
Alt+S    → Sales menu
Alt+C    → Customers
Alt+I    → Inventory
Alt+P    → Purchasing
Alt+W    → Warehouse
Alt+D    → Deliveries
Alt+R    → Reports

Ctrl+F   → Quick Find / Search
Ctrl+N   → New transaction
Ctrl+P   → Print
Ctrl+Q   → Quick EOD

Tab      → Navigate between tiles
Enter    → Open selected tile
Esc      → Back / Close dialog
```

**Deliverable**: Laminated keyboard shortcut card (desk-side reference)

---

## PROJECT TIMELINE SUMMARY

```
PHASE 1: UI REDESIGN (COMPLETE ✅)
  Week 1-2: Inspection, planning, design
  Week 3: Implementation
  Week 4: Build, testing, documentation
  Status: ✅ DELIVERED 2026-03-08

PHASE 2A: PLACEHOLDER MODULES (4-6 weeks)
  Week 1-2: Warehouse & Logistics (5 modules)
  Week 3-4: Customer Service (3 modules)
  Week 5-6: Inventory Enhancement (2 modules)
  Target Completion: May 2026

PHASE 2B: BACKEND INTEGRATION (2-3 weeks, concurrent)
  Dashboard analytics, Quick Find, Reports
  Target Completion: April 2026

PHASE 2C: USER TESTING & TRAINING (2-3 weeks, concurrent)
  UAT sessions, training materials, go-live prep
  Target Completion: May 2026

PHASE 2D: ENHANCEMENTS (4+ weeks, post-Phase 2)
  Multi-location, mobile, role-based dashboards
  Target Completion: June 2026

PHASE 3: MOBILE APP (OPTIONAL, 6-8 weeks)
  iOS/Android warehouse app (.NET MAUI)
  Target Completion: August 2026
```

---

## SUCCESS METRICS

### By Phase 2A Completion:
- ✅ Zero stock-outs due to visibility
- ✅ 95%+ on-time delivery rate
- ✅ <2% inventory variance
- ✅ <24hr service ticket response time
- ✅ 95%+ customer satisfaction

### By Phase 2 Complete (May 2026):
- ✅ Staff trained and confident with new system
- ✅ All dashboards showing real-time data
- ✅ Search functionality reducing order entry time by 30%
- ✅ Reporting automation saving 2hrs/day admin time
- ✅ Zero critical bugs in production

### By Year-End:
- ✅ Mobile app deployed to warehouse team
- ✅ Multi-location management fully operational
- ✅ Role-based dashboards in use
- ✅ System adoption >90% across staff

---

## RESOURCE ALLOCATION

### Team Needed (Phase 2A-2C):
- 1 Senior Backend Engineer (6 weeks)
- 1 Mid-level Backend Engineer (6 weeks)
- 1 Frontend/XAML Developer (4 weeks)
- 1 QA/Tester (4 weeks)
- 1 Business Analyst (liaison with users)
- 1 Technical Writer (documentation)

### Total Effort: ~25 person-weeks

---

## RISK MITIGATION

| Risk | Mitigation |
|------|-----------|
| Database performance | Index key fields; cache reports; test load |
| User adoption lag | Early training; super-users; helpdesk support |
| Missing requirements | UAT sessions; bi-weekly feedback |
| Scope creep | Stick to placeholder requirements; defer nice-to-haves |
| Integration delays | Parallel development; mock APIs early |

---

## DEPENDENCIES & BLOCKERS

**Hard Dependencies**:
- ✅ UI redesign complete (Phase 1)
- Pending: Final approval from ITEQ management
- Pending: IT infrastructure setup (server, database, security)
- Pending: Data migration from old system (if applicable)

**Soft Dependencies**:
- Supplier API integration (if auto-order feature desired)
- GPS/vehicle tracking (if real-time dispatch required)
- Email/SMS notifications (if automated alerts needed)

---

## SIGN-OFF & APPROVAL

**Phase 1 (UI Redesign)**: ✅ COMPLETE
- Approved by: Senior Architect
- Date: 2026-03-08
- Build Status: 0 Errors, 14 pre-existing warnings
- Ready for: Phase 2 Implementation

**Phase 2 (Features)**: 🔄 PENDING APPROVAL
- Awaiting sign-off from: ITEQ Management + IT Director
- Timeline: 4-6 weeks (starting April 2026)
- Budget: [TO BE DETERMINED]
- Resource availability: [TO BE CONFIRMED]

---

## CONTACT & SUPPORT

**For Phase 1 Questions**: Review ITEQ_DESKTOP_REDESIGN_REPORT.md
**For Phase 2 Planning**: Contact Project Manager
**For Technical Details**: Reference IMPLEMENTATION_CHANGELOG.md & DESKTOP_UI_VISUAL_GUIDE.txt

---

**This roadmap is a living document. Update as Phase 2 progresses.**
