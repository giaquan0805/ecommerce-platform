import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { Modal, Button } from "react-bootstrap";
import { isAxiosError } from "axios";

import { adminAIPackageApi } from "../api/adminAIPackageApi";
import { formatCurrency } from "../../../../shared/utils/formatCurrency";
import type { components } from "../../../../shared/api/schema";

type AIPackage = components["schemas"]["AdminAIPackageResponse"];

const getErrorMessage = (error: unknown): string => {
	if (isAxiosError(error)) {
		const message =
			error.response?.data?.detail || error.response?.data?.message;

		if (typeof message === "string") return message;
	}

	return "Thao tác thất bại.";
};

export const AdminAIPackagesPage = () => {
	const queryClient = useQueryClient();

	const [page, setPage] = useState(1);
	const [search, setSearch] = useState("");
	const [status, setStatus] = useState("");

	const [showModal, setShowModal] = useState(false);
	const [editingPackage, setEditingPackage] = useState<AIPackage | null>(null);

	const [name, setName] = useState("");
	const [description, setDescription] = useState("");
	const [price, setPrice] = useState("");
	const [totalCredits, setTotalCredits] = useState("");
	const [durationDays, setDurationDays] = useState("30");

	const packagesQuery = useQuery({
		queryKey: ["admin-ai-packages", page, search, status],

		queryFn: () =>
			adminAIPackageApi.getPackages({
				Page: page,
				PageSize: 10,
				Search: search.trim() || undefined,
				IsActive: status === "" ? undefined : status === "true",
			}),
	});

	const refreshPackages = () => {
		queryClient.invalidateQueries({
			queryKey: ["admin-ai-packages"],
		});

		queryClient.invalidateQueries({
			queryKey: ["ai-packages"],
		});
	};

	const saveMutation = useMutation({
		mutationFn: async () => {
			const request = {
				name: name.trim(),
				description: description.trim() || null,
				price: Number(price),
				totalCredits: Number(totalCredits),
				durationDays: Number(durationDays),
			};

			if (editingPackage) {
				return adminAIPackageApi.updatePackage(
					String(editingPackage.id),
					request,
				);
			}

			return adminAIPackageApi.createPackage(request);
		},

		onSuccess: () => {
			refreshPackages();
			setShowModal(false);
			setPage(1);
		},
	});

	const statusMutation = useMutation({
		mutationFn: async (item: AIPackage) => {
			const id = String(item.id);

			if (item.isActive) {
				await adminAIPackageApi.deactivatePackage(id);
			} else {
				await adminAIPackageApi.activatePackage(id);
			}
		},

		onSuccess: () => {
			refreshPackages();
			setPage(1);
		},
	});

	const openModal = (item?: AIPackage) => {
		saveMutation.reset();

		setEditingPackage(item ?? null);
		setName(item?.name ?? "");
		setDescription(item?.description ?? "");

		setPrice(item?.price != null ? String(item.price) : "");

		setTotalCredits(
			item?.totalCredits != null ? String(item.totalCredits) : "",
		);

		setDurationDays(
			item?.durationDays != null ? String(item.durationDays) : "30",
		);

		setShowModal(true);
	};

	const handleChangeStatus = (item: AIPackage) => {
		const action = item.isActive ? "vô hiệu hóa" : "kích hoạt";

		if (window.confirm(`Bạn có muốn ${action} gói AI này?`)) {
			statusMutation.mutate(item);
		}
	};

	const isValid =
		!!name.trim() &&
		Number(price) > 0 &&
		Number.isInteger(Number(totalCredits)) &&
		Number(totalCredits) > 0 &&
		Number(totalCredits) <= 2147483647 &&
		Number.isInteger(Number(durationDays)) &&
		Number(durationDays) >= 1 &&
		Number(durationDays) <= 365;

	const data = packagesQuery.data;

	return (
		<div className="container-fluid p-3">
			<div className="d-flex justify-content-between align-items-center mb-3">
				<h3 className="mb-0">Quản lý gói AI</h3>

				<button className="btn btn-primary" onClick={() => openModal()}>
					<i className="bi bi-plus-lg me-2" />
					Thêm gói AI
				</button>
			</div>

			{statusMutation.isError && (
				<div className="alert alert-danger">
					{getErrorMessage(statusMutation.error)}
				</div>
			)}

			<div className="card card-outline card-primary">
				<div className="card-header">
					<div className="row g-2">
						<div className="col-md-5">
							<input
								className="form-control"
								placeholder="Tìm kiếm gói AI..."
								value={search}
								maxLength={100}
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
								<option value="true">Hoạt động</option>
								<option value="false">Vô hiệu hóa</option>
							</select>
						</div>
					</div>
				</div>

				<div className="card-body p-0 table-responsive">
					{packagesQuery.isPending ? (
						<p className="p-3">Đang tải...</p>
					) : packagesQuery.isError ? (
						<p className="p-3 text-danger">Không thể tải danh sách gói AI.</p>
					) : (
						<table className="table table-hover align-middle mb-0">
							<thead>
								<tr>
									<th>ID</th>
									<th>Tên gói</th>
									<th>Giá</th>
									<th>Số lượt thử đồ</th>
									<th>Thời hạn</th>
									<th>Trạng thái</th>
									<th>Thao tác</th>
								</tr>
							</thead>

							<tbody>
								{data?.items?.map((item) => (
									<tr key={item.id}>
										<td>#{item.id}</td>

										<td>
											<strong>{item.name}</strong>

											<div
												className="small text-muted"
												style={{ maxWidth: 250 }}
											>
												{item.description}
											</div>
										</td>

										<td className="fw-semibold">
											{formatCurrency(item.price ?? 0)}
										</td>

										<td>{item.totalCredits} lượt</td>

										<td>{item.durationDays} ngày</td>

										<td>
											<span
												className={`badge ${
													item.isActive
														? "text-bg-success"
														: "text-bg-secondary"
												}`}
											>
												{item.isActive ? "Hoạt động" : "Vô hiệu hóa"}
											</span>
										</td>

										<td>
											<div className="d-flex gap-2">
												<button
													className="btn btn-sm btn-outline-primary"
													onClick={() => openModal(item)}
												>
													Sửa
												</button>

												<button
													className={`btn btn-sm ${
														item.isActive
															? "btn-outline-danger"
															: "btn-outline-success"
													}`}
													disabled={statusMutation.isPending}
													onClick={() => handleChangeStatus(item)}
												>
													{item.isActive ? "Vô hiệu hóa" : "Kích hoạt"}
												</button>
											</div>
										</td>
									</tr>
								))}

								{!data?.items?.length && (
									<tr>
										<td colSpan={7} className="text-center py-4">
											Không tìm thấy gói AI.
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

			{/* Modal thêm / sửa gói AI */}
			<Modal
				show={showModal}
				onHide={() => {
					if (!saveMutation.isPending) {
						setShowModal(false);
					}
				}}
				centered
			>
				<form
					onSubmit={(e) => {
						e.preventDefault();

						if (isValid) saveMutation.mutate();
					}}
				>
					<Modal.Header closeButton={!saveMutation.isPending}>
						<Modal.Title>
							{editingPackage ? "Cập nhật gói AI" : "Thêm gói AI"}
						</Modal.Title>
					</Modal.Header>

					<Modal.Body>
						<div className="mb-3">
							<label className="form-label">Tên gói *</label>

							<input
								className="form-control"
								required
								maxLength={100}
								value={name}
								onChange={(e) => setName(e.target.value)}
							/>
						</div>

						<div className="mb-3">
							<label className="form-label">Mô tả</label>

							<textarea
								className="form-control"
								rows={3}
								maxLength={500}
								value={description}
								onChange={(e) => setDescription(e.target.value)}
							/>
						</div>

						<div className="mb-3">
							<label className="form-label">Giá gói AI (VNĐ) *</label>

							<input
								type="number"
								className="form-control"
								min={1}
								max={999999999999}
								step={1}
								required
								value={price}
								onChange={(e) => setPrice(e.target.value)}
							/>
						</div>

						<div className="mb-3">
							<label className="form-label">Tổng số lượt thử đồ *</label>

							<input
								type="number"
								className="form-control"
								min={1}
								max={2147483647}
								step={1}
								required
								value={totalCredits}
								onChange={(e) => setTotalCredits(e.target.value)}
							/>
						</div>

						<div className="mb-3">
							<label className="form-label">Thời hạn (ngày) *</label>

							<input
								type="number"
								className="form-control"
								min={1}
								max={365}
								step={1}
								required
								value={durationDays}
								onChange={(e) => setDurationDays(e.target.value)}
							/>
						</div>

						{saveMutation.isError && (
							<div className="alert alert-danger">
								{getErrorMessage(saveMutation.error)}
							</div>
						)}
					</Modal.Body>

					<Modal.Footer>
						<Button
							variant="secondary"
							disabled={saveMutation.isPending}
							onClick={() => setShowModal(false)}
						>
							Hủy
						</Button>

						<Button type="submit" disabled={saveMutation.isPending || !isValid}>
							{saveMutation.isPending ? "Đang lưu..." : "Lưu gói AI"}
						</Button>
					</Modal.Footer>
				</form>
			</Modal>
		</div>
	);
};
