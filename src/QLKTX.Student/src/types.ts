export interface Result<T> {
  IsSuccess: boolean;
  Error?: string | null;
  ErrorCode?: string | null;
  Value?: T;
}

export interface PagedResult<T> {
  Items: T[];
  TotalCount: number;
  Page: number;
  PageSize: number;
  TotalPages: number;
  HasPreviousPage: boolean;
  HasNextPage: boolean;
}

export interface User {
  Id: number;
  UserName: string;
  Email: string;
  FullName: string;
  PhoneNumber?: string | null;
  RoleName: string;
  StudentCode?: string | null;
  Department?: string | null;
  ClassName?: string | null;
  AvatarUrl?: string | null;
  IsActive: boolean;
  IsEmailConfirmed: boolean;
  LastLoginAt?: string | null;
}

export interface LoginResponse {
  AccessToken: string;
  RefreshToken: string;
  User: User;
}

export interface RefreshTokenResponse {
  AccessToken: string;
  RefreshToken: string;
}

export interface RegistrationPeriod {
  Id: number;
  Code: string;
  Name: string;
  StartDate: string;
  EndDate: string;
  RegistrationOpen: string;
  RegistrationClose: string;
  IsActive: boolean;
  RegistrationCount: number;
  IsOpen: boolean;
}

export const RegistrationStatus = {
  Pending: 1,
  Submitted: 2,
  Approved: 3,
  Rejected: 4,
  Cancelled: 5,
  Expired: 6,
} as const;

export type RegistrationStatusValue = (typeof RegistrationStatus)[keyof typeof RegistrationStatus];

export interface Registration {
  Id: number;
  StudentId: number;
  StudentName: string;
  StudentCode?: string | null;
  StudentEmail: string;
  StudentClassName?: string | null;
  RegistrationPeriodId: number;
  PeriodCode: string;
  PeriodName: string;
  PreferredAreaId?: number | null;
  PreferredAreaName?: string | null;
  PreferredAreaId2?: number | null;
  PreferredArea2Name?: string | null;
  PreferredRoomTypeId?: number | null;
  PreferredRoomTypeName?: string | null;
  PreferredFloor?: number | null;
  Status: RegistrationStatusValue;
  StatusName: string;
  AssignedRoomId?: number | null;
  AssignedRoomNumber?: string | null;
  AssignedRoomAreaName?: string | null;
  ReviewedById?: number | null;
  ReviewedByName?: string | null;
  ReviewedAt?: string | null;
  RejectionReason?: string | null;
  Notes?: string | null;
  CreatedAt: string;
}

export interface RegisterForRoomRequest {
  PreferredAreaId: number;
  PreferredAreaId2?: number | null;
  PreferredRoomTypeId?: number | null;
  PreferredFloor?: number | null;
  Notes?: string | null;
}

export interface Area {
  Id: number;
  Code: string;
  Name: string;
  Description?: string | null;
  IsActive: boolean;
  SortOrder: number;
  RoomCount: number;
}

export interface RoomType {
  Id: number;
  Code: string;
  Name: string;
  Capacity: number;
  BasePrice: number;
  Description?: string | null;
  IsActive: boolean;
  RoomCount: number;
}

export interface NotificationItem {
  Id: number;
  Title: string;
  Message: string;
  Type: number;
  ReferenceId?: number | null;
  ReferenceType?: string | null;
  IsRead: boolean;
  CreatedAt: string;
}

export interface UnreadCount {
  Unread: number;
}

export const InvoiceStatus = {
  Unpaid: 1,
  Partial: 2,
  Paid: 3,
  Overdue: 4,
  Cancelled: 5,
} as const;

export type InvoiceStatusValue = (typeof InvoiceStatus)[keyof typeof InvoiceStatus];

export interface InvoiceDetail {
  Id: number;
  Description: string;
  Quantity: number;
  UnitPrice: number;
  Amount: number;
  OldIndex?: number | null;
  NewIndex?: number | null;
  RecordedAt: string;
  RecordedByName?: string | null;
}

export interface PaymentTransaction {
  Id: number;
  TransactionCode: string;
  Amount: number;
  PaymentMethod: string;
  Status: number;
  CompletedAt?: string | null;
  CreatedAt: string;
}

export interface Invoice {
  Id: number;
  InvoiceCode: string;
  StudentId: number;
  StudentName: string;
  StudentCode?: string | null;
  RoomNumber?: string | null;
  AreaName?: string | null;
  ContractCode?: string | null;
  InvoiceTypeId: number;
  InvoiceTypeCode: string;
  InvoiceTypeName: string;
  InvoiceTypeUnit: string;
  BillingMonth: string;
  Amount: number;
  PaidAmount: number;
  RemainingAmount: number;
  Status: InvoiceStatusValue;
  IsOverdue: boolean;
  DueDate: string;
  PaidAt?: string | null;
  PaymentMethod?: string | null;
  TransactionId?: string | null;
  Notes?: string | null;
  HasMeterReading: boolean;
  CreatedAt: string;
  Details: InvoiceDetail[];
  Transactions: PaymentTransaction[];
}

export interface InvoiceFilter {
  Page?: number;
  PageSize?: number;
  Status?: number | null;
  BillingMonth?: string | null;
  Search?: string | null;
  OverdueOnly?: boolean;
}

export interface PaymentInit {
  InvoiceId: number;
  InvoiceCode: string;
  TransactionCode: string;
  Amount: number;
  PaymentMethod: string;
  PaymentUrl: string;
  ReturnUrl?: string | null;
}

export const MaintenanceStatus = {
  Submitted: 1,
  Assigned: 2,
  InProgress: 3,
  WaitingParts: 4,
  Completed: 5,
  Cancelled: 6,
  Rejected: 7,
} as const;

export type MaintenanceStatusValue = (typeof MaintenanceStatus)[keyof typeof MaintenanceStatus];

export const MaintenancePriority = {
  Low: 1,
  Normal: 2,
  High: 3,
  Urgent: 4,
} as const;

export type MaintenancePriorityValue = (typeof MaintenancePriority)[keyof typeof MaintenancePriority];

export interface MaintenanceUpdateItem {
  Id: number;
  Status: MaintenanceStatusValue;
  StatusName: string;
  Description?: string | null;
  ImageUrls?: string | null;
  UpdaterName: string;
  CreatedAt: string;
}

export interface MaintenanceRequest {
  Id: number;
  RequestCode: string;
  StudentId: number;
  StudentName: string;
  StudentCode?: string | null;
  StudentClassName?: string | null;
  RoomId: number;
  RoomNumber: string;
  AreaName: string;
  Title: string;
  Description?: string | null;
  Priority: MaintenancePriorityValue;
  PriorityName: string;
  Category: string;
  Status: MaintenanceStatusValue;
  StatusName: string;
  AssignedTo?: number | null;
  AssigneeName?: string | null;
  EstimatedCost?: number | null;
  ActualCost?: number | null;
  StartedAt?: string | null;
  CompletedAt?: string | null;
  RejectionReason?: string | null;
  StudentRating?: number | null;
  StudentFeedback?: string | null;
  CreatedAt: string;
  UpdatedAt?: string | null;
  CanRate: boolean;
  Updates: MaintenanceUpdateItem[];
}

export interface MaintenanceFilter {
  Page?: number;
  PageSize?: number;
  Status?: number | null;
  Priority?: number | null;
  Search?: string | null;
}

export interface CreateMaintenanceRequest {
  Title: string;
  Description: string;
  Category: string;
  Priority: number;
}

export interface RateMaintenanceRequest {
  Rating: number;
  Feedback?: string | null;
}
