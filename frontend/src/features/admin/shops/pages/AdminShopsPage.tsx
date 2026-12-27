import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { Modal, Button } from "react-bootstrap";
import { isAxiosError } from "axios";

import { adminShopApi } from "../api/adminShopApi";
import { formatCurrency } from "../../../../shared/utils/formatCurrency";

type ShopAction = "approve" | "reject" | "suspend" | "restore";

const shopStatuses: Record<string, { label: string; color: string }> = {
	Pending: { label: "Chờ duyệt", color: "warning" },
	Active: { label: "Hoạt động", color: "success" },
	Rejected: { label: "Đã từ chối", color: "danger" },
	Suspended: { label: "Đình chỉ", color: "secondary" },
};

const actionLabels: Record<ShopAction, string> = {
	approve: "Duyệt cửa hàng",
	reject: "Từ chối cửa hàng",
	suspend: "Đình chỉ cửa hàng",
	restore: "Khôi phục cửa hàng",
};

const ShopStatusBadge = ({ status }: { status?: string }) => {
	const info = shopStatuses[status ?? ""];

	return (
		<span className={`badge text-bg-${info?.color ?? "secondary"}`}>
			{info?.label ?? status ?? "—"}
		</span>
	);
};

export const AdminShopsPage = () => {
	const queryClient = useQueryClient();

	const [page, setPage] = useState(1);
	const [search, setSearch] = useState("");
	const [status, setStatus] = useState("");

	const [selectedId, setSelectedId] = useState<string | null>(null);
	const [action, setAction] = useState<ShopAction | null>(null);
	const [reason, setReason] = useState("");
	const [message, setMessage] = useState("");

	// Danh sách cửa hàng
	const shopsQuery = useQuery({
		queryKey: ["admin-shops", page, search, status],
		queryFn: () =>
			adminShopApi.getShops({
				Page: page,
				PageSize: 10,
				Search: search.trim() || undefined,
				Status: status === "" ? undefined : Number(status),
			}),
	});

	// Chi tiết cửa hàng
	const detailQuery = useQuery({
		queryKey: ["admin-shop-detail", selectedId],
		queryFn: () => adminShopApi.getShopById(selectedId!),
		enabled: selectedId !== null,
	});

	const actionMutation = useMutation({
		mutationFn: async ({
			id,
			action,
			reason,
		}: {
			id: string;
			action: ShopAction;
			reason: string;
		}) => {
			switch (action) {
				case "approve":
					return adminShopApi.approveShop(id);

				case "reject":
					return adminShopApi.rejectShop(id, {
						reason: reason.trim(),
					});

				case "suspend":
					return adminShopApi.suspendShop(id);

				case "restore":
					return adminShopApi.restoreShop(id);
			}
		},

		onSuccess: () => {
			queryClient.invalidateQueries({
				queryKey: ["admin-shops"],
			});

			queryClient.invalidateQueries({
				queryKey: ["admin-shop-detail"],
			});

			queryClient.invalidateQueries({
				queryKey: ["admin-dashboard"],
			});

			setMessage("Cập nhật trạng thái cửa hàng thành công.");
			closeModal();
		},
	});

	const closeModal = () => {
		setSelectedId(null);
		setAction(null);
		setReason("");
		actionMutation.reset();
	};

	const selectAction = (value: ShopAction) => {
		actionMutation.reset();
		setReason("");
		setAction(value);
	};

	const handleConfirm = () => {
		if (!selectedId || !action) return;

		if (action === "reject" && !reason.trim()) return;

		actionMutation.mutate({
			id: selectedId,
			action,
			reason,
		});
	};

	const data = shopsQuery.data;
	const shop = detailQuery.data;

	const mutationError = actionMutation.error;

	const errorMessage = isAxiosError(mutationError)
		? mutationError.response?.data?.detail ||
			mutationError.response?.data?.message ||
			"Không thể cập nhật trạng thái cửa hàng."
		: "Không thể cập nhật trạng thái cửa hàng.";

	return (
		<div className="container-fluid p-3">
			<h3 className="mb-3">Quản lý cửa hàng</h3>

			{message && (
				<div className="alert alert-success alert-dismissible">
					{message}

					<button
						type="button"
						className="btn-close"
						onClick={() => setMessage("")}
					/>
				</div>
			)}

			<div className="card card-outline card-primary">
				<div className="card-header">
					<div className="row g-2">
						<div className="col-md-5">
							<input
								className="form-control"
								placeholder="Tìm theo tên cửa hàng, chủ sở hữu..."
								value={search}
								maxLength={200}
								onChange={(e) => {
									setSearch(e.target.value);
									setPage(1);
								}}
							/>
						</div>

						<div className="col-md-3">
							<select
								className="form-select"
								value={status}
								onChange={(e) => {
									setStatus(e.target.value);
									setPage(1);
								}}
							>
								<option value="">Tất cả trạng thái</option>
								<option value="0">Chờ duyệt</option>
								<option value="1">Hoạt động</option>
								<option value="2">Đã từ chối</option>
								<option value="3">Đình chỉ</option>
							</select>
						</div>
					</div>
				</div>

				<div className="card-body p-0 table-responsive">
					{shopsQuery.isPending ? (
						<div className="p-3">Đang tải...</div>
					) : shopsQuery.isError ? (
						<div className="p-3 text-danger">
							Không thể tải danh sách cửa hàng.
						</div>
					) : (
						<table className="table table-hover align-middle mb-0">
							<thead>
								<tr>
									<th>ID</th>
									<th>Cửa hàng</th>
									<th>Chủ sở hữu</th>
									<th>Sản phẩm</th>
									<th>Trạng thái</th>
									<th>Ngày đăng ký</th>
									<th>Thao tác</th>
								</tr>
							</thead>

							<tbody>
								{data?.items?.map((item) => (
									<tr key={item.id}>
										<td>#{item.id}</td>

										<td>
											<div className="d-flex align-items-center gap-2">
												{item.logoUrl && (
													<img
														src={item.logoUrl}
														alt={item.name}
														width={45}
														height={45}
														className="rounded object-fit-cover"
													/>
												)}

												<strong>{item.name}</strong>
											</div>
										</td>

										<td>
											<div>{item.ownerFullName}</div>
											<small className="text-muted">{item.ownerEmail}</small>
										</td>

										<td>{item.productCount}</td>

										<td>
											<ShopStatusBadge status={item.status} />
										</td>

										<td>
											{item.createdAt
												? new Date(item.createdAt).toLocaleDateString("vi-VN")
												: "—"}
										</td>

										<td>
											<button
												className="btn btn-sm btn-outline-primary"
												onClick={() => {
													setSelectedId(String(item.id));
												}}
											>
												<i className="bi bi-eye me-1" />
												Chi tiết
											</button>
										</td>
									</tr>
								))}

								{!data?.items?.length && (
									<tr>
										<td colSpan={7} className="text-center py-4">
											Không tìm thấy cửa hàng.
										</td>
									</tr>
								)}
							</tbody>
						</table>
					)}
				</div>

				<div className="card-footer d-flex justify-content-end align-items-center gap-2">
					<button
						className="btn btn-sm btn-outline-secondary"
						disabled={!data?.hasPreviousPage}
						onClick={() => setPage((p) => p - 1)}
					>
						Trước
					</button>

					<span>
						Trang {page}/{Math.max(1, Number(data?.totalPages ?? 0))}
					</span>

					<button
						className="btn btn-sm btn-outline-secondary"
						disabled={!data?.hasNextPage}
						onClick={() => setPage((p) => p + 1)}
					>
						Sau
					</button>
				</div>
			</div>

			{/* Modal chi tiết cửa hàng */}
			<Modal
				show={selectedId !== null}
				onHide={() => {
					if (!actionMutation.isPending) closeModal();
				}}
				size="lg"
				centered
			>
				<Modal.Header closeButton={!actionMutation.isPending}>
					<Modal.Title>Chi tiết cửa hàng</Modal.Title>
				</Modal.Header>

				<Modal.Body>
					{detailQuery.isPending ? (
						<p>Đang tải...</p>
					) : detailQuery.isError ? (
						<p className="text-danger">Không thể tải thông tin cửa hàng.</p>
					) : (
						shop && (
							<>
								{shop.bannerUrl && (
									<img
										src={shop.bannerUrl}
										alt="Banner cửa hàng"
										className="w-100 rounded mb-3"
										style={{
											height: 180,
											objectFit: "cover",
										}}
									/>
								)}

								<div className="d-flex align-items-center gap-3 mb-3">
									{shop.logoUrl && (
										<img
											src={shop.logoUrl}
											alt={shop.name}
											width={80}
											height={80}
											className="rounded object-fit-cover"
										/>
									)}

									<div>
										<h4>{shop.name}</h4>
										<ShopStatusBadge status={shop.status} />
									</div>
								</div>

								<table className="table table-bordered">
									<tbody>
										<tr>
											<th>Mã cửa hàng</th>
											<td>#{shop.id}</td>
										</tr>
										<tr>
											<th>Chủ sở hữu</th>
											<td>{shop.ownerFullName || "—"}</td>
										</tr>
										<tr>
											<th>Email</th>
											<td>{shop.ownerEmail || "—"}</td>
										</tr>
										<tr>
											<th>Mô tả</th>
											<td>{shop.description || "Chưa có mô tả"}</td>
										</tr>
										<tr>
											<th>Số sản phẩm</th>
											<td>{shop.productCount}</td>
										</tr>
										<tr>
											<th>Phí vận chuyển</th>
											<td>{formatCurrency(shop.defaultShippingFee ?? 0)}</td>
										</tr>
										<tr>
											<th>Ngày đăng ký</th>
											<td>
												{shop.createdAt
													? new Date(shop.createdAt).toLocaleString("vi-VN")
													: "—"}
											</td>
										</tr>
										<tr>
											<th>Ngày phê duyệt</th>
											<td>
												{shop.approvedAt
													? new Date(shop.approvedAt).toLocaleString("vi-VN")
													: "Chưa phê duyệt"}
											</td>
										</tr>
									</tbody>
								</table>

								{shop.rejectionReason && (
									<div className="alert alert-danger">
										Lý do từ chối: {shop.rejectionReason}
									</div>
								)}

								{action && (
									<div className="border rounded p-3 mt-3">
										<h6>{actionLabels[action]}</h6>

										<p>Bạn có chắc chắn muốn thực hiện thao tác này?</p>

										{action === "reject" && (
											<textarea
												className="form-control"
												rows={3}
												maxLength={500}
												placeholder="Nhập lý do từ chối..."
												value={reason}
												disabled={actionMutation.isPending}
												onChange={(e) => setReason(e.target.value)}
											/>
										)}
									</div>
								)}

								{actionMutation.isError && (
									<div className="alert alert-danger mt-3">
										{typeof errorMessage === "string"
											? errorMessage
											: "Không thể cập nhật cửa hàng."}
									</div>
								)}
							</>
						)
					)}
				</Modal.Body>

				<Modal.Footer>
					{!action && shop && !detailQuery.isError && (
						<>
							{shop.status === "Pending" && (
								<>
									<Button
										variant="success"
										onClick={() => selectAction("approve")}
									>
										Phê duyệt
									</Button>

									<Button
										variant="danger"
										onClick={() => selectAction("reject")}
									>
										Từ chối
									</Button>
								</>
							)}

							{shop.status === "Active" && (
								<Button
									variant="danger"
									onClick={() => selectAction("suspend")}
								>
									Đình chỉ
								</Button>
							)}

							{shop.status === "Suspended" && (
								<Button
									variant="success"
									onClick={() => selectAction("restore")}
								>
									Khôi phục
								</Button>
							)}
						</>
					)}

					{action ? (
						<>
							<Button
								variant="secondary"
								disabled={actionMutation.isPending}
								onClick={() => {
									setAction(null);
									setReason("");
									actionMutation.reset();
								}}
							>
								Hủy
							</Button>

							<Button
								variant={
									action === "reject" || action === "suspend"
										? "danger"
										: "success"
								}
								disabled={
									actionMutation.isPending ||
									(action === "reject" && !reason.trim())
								}
								onClick={handleConfirm}
							>
								{actionMutation.isPending ? "Đang xử lý..." : "Xác nhận"}
							</Button>
						</>
					) : (
						<Button variant="secondary" onClick={closeModal}>
							Đóng
						</Button>
					)}
				</Modal.Footer>
			</Modal>
		</div>
	);
};
