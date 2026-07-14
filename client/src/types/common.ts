export interface PaginatedList<T> {
  data: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface DropdownItem {
  id: string;
  label: string;
}

export interface PaginationFilter {
  pageNumber: number;
  pageSize: number;
  searchKeyword?: string;
}