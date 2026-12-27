import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Alert, Badge, Button, Modal, Spinner, Table } from "react-bootstrap";
import { Link } from "react-router";

import { tryOnHistoryApi } from "../api/tryOnHistoryApi";
import { PrivateTryOnImage } from "../components/PrivateTryOnImage";
import { useAuth } from "../../auth/context/AuthContext";
import { getApiError } from "../../../shared/utils/getApiError";

const getStatusLabel = (status?: string) => {
	switch (status) {
		case "Pending":
			return "Đang chờ";
		case "Processing":
			return "Đang xử lý";
		case "Succeeded":
			return "Thành công";
		case "Failed":
			return "Thất bại";
		case "TimedOut":
			return "Quá thời gian";
		default:
			return status ?? "Không xác định";
	}
};

const getStatusColor = (status?: string) => {
	switch (status) {
		case "Succeeded":
			return "success";
		case "Failed":
		case "TimedOut":
			return "danger";
		case "Processing":
			return "primary";
		case "Pending":
			return "warning";
		default:
			return "secondary";
	}
};

const formatDate = (value?: string | null) => {
	return value ? new Date(value).toLocaleString("vi-VN") : "—";
};

export const TryOnHistoryPage = () => {
	const { user } = useAuth();

	const [page, setPage] = useState(1);

	const [selectedId, setSelectedId] = useState<number | string | null>(null);

	const historyQuery = useQuery({
		queryKey: ["try-on-history", user?.userId, page],
		queryFn: () => tryOnHistoryApi.getHistory(page),
		enabled: Boolean(user?.userId),
		refetchOnMount: "always",
	});

	const detailQuery = useQuery({
		queryKey: ["try-on-detail", user?.userId, selectedId],
		queryFn: () => tryOnHistoryApi.getById(selectedId!),
		enabled: selectedId !== null,
		staleTime: 0,
	});

	const items = historyQuery.data?.items ?? [];
	const detail = detailQuery.data;

	return (
		<section className="bg-white rounded p-4">
			<h4>Lịch sử thử đồ AI</h4>

			<p className="text-secondary">
				Quản lý và xem lại kết quả thử đồ của bạn.
			</p>

			<hr />

			<Alert variant="info">
				Ảnh cá nhân và kết quả thử đồ chỉ có thể truy cập trong thời hạn lưu trữ
				7 ngày.
			</Alert>

			{historyQuery.isPending ? (
				<div className="text-center py-4">
					<Spinner animation="border" />
				</div>
			) : historyQuery.isError ? (
				<Alert variant="danger">{getApiError(historyQuery.error)}</Alert>
			) : items.length === 0 ? (
				<div className="text-center text-secondary py-5">
					<p>Bạn chưa có lịch sử thử đồ AI.</p>

					<Link to="/products">Khám phá sản phẩm</Link>
				</div>
			) : (
				<Table responsive hover className="align-middle">
					<thead className="table-light">
						<tr>
							<th>Sản phẩm</th>
							<th>Màu sắc</th>
							<th>Ngày thử</th>
							<th>Trạng thái</th>
							<th>Thao tác</th>
						</tr>
					</thead>

					<tbody>
						{items.map((item) => (
							<tr key={item.id}>
								<td>
									<div className="d-flex align-items-center gap-3">
										{item.garmentImageUrl && (
											<img
												src={item.garmentImageUrl}
												alt={item.productName}
												width={65}
												height={80}
												className="rounded border object-fit-cover"
											/>
										)}

										<div>
											<Link
												to={`/products/${item.productId}`}
												className="text-dark text-decoration-none fw-semibold"
											>
												{item.productName}
											</Link>

											<div className="small text-secondary">
												{item.shopName}
											</div>
										</div>
									</div>
								</td>

								<td>{item.selectedColor}</td>

								<td>{formatDate(item.createdAt)}</td>

								<td>
									<Badge bg={getStatusColor(item.status)}>
										{getStatusLabel(item.status)}
									</Badge>
								</td>

								<td>
									<Button
										size="sm"
										variant="outline-secondary"
										disabled={item.id == null}
										onClick={() => setSelectedId(item.id ?? null)}
									>
										Chi tiết
									</Button>
								</td>
							</tr>
						))}
					</tbody>
				</Table>
			)}

			{Number(historyQuery.data?.totalPages ?? 0) > 1 && (
				<div className="d-flex justify-content-end align-items-center gap-2 mt-3">
					<Button
						size="sm"
						variant="outline-secondary"
						disabled={!historyQuery.data?.hasPreviousPage}
						onClick={() => setPage((prev) => prev - 1)}
					>
						Trước
					</Button>

					<span>
						Trang {page}/{historyQuery.data?.totalPages}
					</span>

					<Button
						size="sm"
						variant="outline-secondary"
						disabled={!historyQuery.data?.hasNextPage}
						onClick={() => setPage((prev) => prev + 1)}
					>
						Sau
					</Button>
				</div>
			)}

			<Modal
				show={selectedId !== null}
				onHide={() => setSelectedId(null)}
				size="lg"
				centered
			>
				<Modal.Header closeButton>
					<Modal.Title>Kết quả thử đồ AI</Modal.Title>
				</Modal.Header>

				<Modal.Body>
					{detailQuery.isPending || detailQuery.isFetching ? (
						<div className="text-center py-4">
							<Spinner animation="border" />
						</div>
					) : detailQuery.isError ? (
						<Alert variant="danger">{getApiError(detailQuery.error)}</Alert>
					) : detail ? (
						<>
							<h5>{detail.productName}</h5>

							<div className="text-secondary mb-2">
								Cửa hàng: {detail.shopName}
							</div>

							<div className="mb-3">Màu sắc: {detail.selectedColor}</div>

							<Badge bg={getStatusColor(detail.status)}>
								{getStatusLabel(detail.status)}
							</Badge>

							<div className="row g-3 mt-2">
								<div className="col-md-6">
									<h6 className="text-center">Ảnh của bạn</h6>

									{detail.inputImageUrl ? (
										<PrivateTryOnImage
											key={detail.inputImageUrl}
											url={detail.inputImageUrl}
											alt="Ảnh gốc"
										/>
									) : (
										<div className="bg-light text-center py-5 rounded">
											Ảnh không khả dụng
										</div>
									)}
								</div>

								<div className="col-md-6">
									<h6 className="text-center">Kết quả thử đồ</h6>

									{detail.outputImageUrl ? (
										<PrivateTryOnImage
											key={detail.outputImageUrl}
											url={detail.outputImageUrl}
											alt="Kết quả thử đồ AI"
										/>
									) : (
										<div className="bg-light text-center py-5 rounded">
											Chưa có kết quả hoặc ảnh đã hết hạn
										</div>
									)}
								</div>
							</div>

							{detail.errorMessage && (
								<Alert variant="danger" className="mt-3">
									{detail.errorMessage}
								</Alert>
							)}

							<div className="small text-secondary mt-3">
								Ngày thử: {formatDate(detail.createdAt)}
							</div>

							<div className="small text-secondary">
								Hết hạn: {formatDate(detail.expiresAt)}
							</div>
						</>
					) : null}
				</Modal.Body>

				<Modal.Footer>
					<Button variant="secondary" onClick={() => setSelectedId(null)}>
						Đóng
					</Button>

					{detail && detail.productId != null && (
						<Link
							to={`/products/${detail.productId}`}
							className="btn btn-outline-danger"
							onClick={() => setSelectedId(null)}
						>
							Xem sản phẩm
						</Link>
					)}
				</Modal.Footer>
			</Modal>
		</section>
	);
};
