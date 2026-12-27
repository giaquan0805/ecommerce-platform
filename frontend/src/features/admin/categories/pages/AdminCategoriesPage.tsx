import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { Modal, Button } from "react-bootstrap";
import { isAxiosError } from "axios";

import { adminCategoryApi } from "../api/adminCategoryApi";
import type { components } from "../../../../shared/api/schema";

type Category = components["schemas"]["AdminCategoryResponse"];
type MixMatchGroup = components["schemas"]["MixMatchGroup"];

const mixMatchGroups: Record<MixMatchGroup, string> = {
	Unspecified: "Chưa phân loại",
	Top: "Áo",
	Bottom: "Quần / Chân váy",
	Footwear: "Giày dép",
	Bag: "Túi xách",
	Dress: "Váy liền",
	Outerwear: "Áo khoác",
	Accessory: "Phụ kiện",
};

const getErrorMessage = (error: unknown) => {
	if (isAxiosError(error)) {
		return (
			error.response?.data?.detail ||
			error.response?.data?.message ||
			"Thao tác thất bại."
		);
	}

	return "Thao tác thất bại.";
};

export const AdminCategoriesPage = () => {
	const queryClient = useQueryClient();

	const [page, setPage] = useState(1);
	const [search, setSearch] = useState("");
	const [status, setStatus] = useState("");

	const [showModal, setShowModal] = useState(false);
	const [editingCategory, setEditingCategory] = useState<Category | null>(null);

	const [name, setName] = useState("");
	const [parentId, setParentId] = useState("");
	const [mixMatchGroup, setMixMatchGroup] =
		useState<MixMatchGroup>("Unspecified");

	const categoriesQuery = useQuery({
		queryKey: ["admin-categories", page, search, status],
		queryFn: () =>
			adminCategoryApi.getCategories({
				Page: page,
				PageSize: 10,
				Search: search.trim() || undefined,
				IsActive: status === "" ? undefined : status === "true",
			}),
	});

	const parentsQuery = useQuery({
		queryKey: ["admin-category-options"],
		queryFn: adminCategoryApi.getAllCategories,
		enabled: showModal,
	});

	const refreshCategories = () => {
		queryClient.invalidateQueries({
			queryKey: ["admin-categories"],
		});

		queryClient.invalidateQueries({
			queryKey: ["admin-category-options"],
		});

		queryClient.invalidateQueries({
			queryKey: ["categories"],
		});
	};

	const saveMutation = useMutation({
		mutationFn: async () => {
			const request = {
				name: name.trim(),
				parentId: parentId || null,
				mixMatchGroup,
			};

			if (editingCategory) {
				return adminCategoryApi.updateCategory(
					String(editingCategory.id),
					request,
				);
			}

			return adminCategoryApi.createCategory(request);
		},

		onSuccess: () => {
			refreshCategories();
			setShowModal(false);
			setPage(1);
		},
	});

	const statusMutation = useMutation({
		mutationFn: async (category: Category) => {
			const id = String(category.id);

			if (category.isActive) {
				await adminCategoryApi.deactivateCategory(id);
			} else {
				await adminCategoryApi.activateCategory(id);
			}
		},

		onSuccess: () => {
			refreshCategories();
			setPage(1);
		},
	});

	const openModal = (category?: Category) => {
		saveMutation.reset();

		setEditingCategory(category ?? null);
		setName(category?.name ?? "");
		setParentId(category?.parentId != null ? String(category.parentId) : "");
		setMixMatchGroup(category?.mixMatchGroup ?? "Unspecified");

		setShowModal(true);
	};

	const handleChangeStatus = (category: Category) => {
		const action = category.isActive ? "vô hiệu hóa" : "kích hoạt";

		if (window.confirm(`Bạn có muốn ${action} danh mục này?`)) {
			statusMutation.mutate(category);
		}
	};

	const data = categoriesQuery.data;

	return (
		<div className="container-fluid p-3">
			<div className="d-flex justify-content-between align-items-center mb-3">
				<h3 className="mb-0">Quản lý danh mục</h3>

				<button className="btn btn-primary" onClick={() => openModal()}>
					<i className="bi bi-plus-lg me-2" />
					Thêm danh mục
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
								placeholder="Tìm kiếm danh mục..."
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
								<option value="true">Hoạt động</option>
								<option value="false">Vô hiệu hóa</option>
							</select>
						</div>
					</div>
				</div>

				<div className="card-body p-0 table-responsive">
					{categoriesQuery.isPending ? (
						<p className="p-3">Đang tải...</p>
					) : categoriesQuery.isError ? (
						<p className="p-3 text-danger">Không thể tải danh mục.</p>
					) : (
						<table className="table table-hover align-middle mb-0">
							<thead>
								<tr>
									<th>ID</th>
									<th>Tên danh mục</th>
									<th>Danh mục cha</th>
									<th>Nhóm phối đồ</th>
									<th>Sản phẩm</th>
									<th>Trạng thái</th>
									<th>Thao tác</th>
								</tr>
							</thead>

							<tbody>
								{data?.items?.map((category) => (
									<tr key={category.id}>
										<td>#{category.id}</td>

										<td className="fw-semibold">{category.name}</td>

										<td>{category.parentName || "Danh mục gốc"}</td>

										<td>
											{mixMatchGroups[category.mixMatchGroup ?? "Unspecified"]}
										</td>

										<td>{category.productCount}</td>

										<td>
											<span
												className={`badge ${
													category.isActive
														? "text-bg-success"
														: "text-bg-secondary"
												}`}
											>
												{category.isActive ? "Hoạt động" : "Vô hiệu hóa"}
											</span>
										</td>

										<td>
											<div className="d-flex gap-2">
												<button
													className="btn btn-sm btn-outline-primary"
													onClick={() => openModal(category)}
												>
													Sửa
												</button>

												<button
													className={`btn btn-sm ${
														category.isActive
															? "btn-outline-danger"
															: "btn-outline-success"
													}`}
													disabled={statusMutation.isPending}
													onClick={() => handleChangeStatus(category)}
												>
													{category.isActive ? "Vô hiệu hóa" : "Kích hoạt"}
												</button>
											</div>
										</td>
									</tr>
								))}

								{!data?.items?.length && (
									<tr>
										<td colSpan={7} className="text-center py-4">
											Không tìm thấy danh mục.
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

			{/* Modal thêm / sửa danh mục */}
			<Modal
				show={showModal}
				onHide={() => {
					if (!saveMutation.isPending) setShowModal(false);
				}}
				centered
			>
				<form
					onSubmit={(e) => {
						e.preventDefault();

						if (name.trim()) saveMutation.mutate();
					}}
				>
					<Modal.Header closeButton={!saveMutation.isPending}>
						<Modal.Title>
							{editingCategory ? "Cập nhật danh mục" : "Thêm danh mục"}
						</Modal.Title>
					</Modal.Header>

					<Modal.Body>
						<div className="mb-3">
							<label className="form-label">Tên danh mục *</label>

							<input
								className="form-control"
								value={name}
								required
								maxLength={150}
								onChange={(e) => setName(e.target.value)}
							/>
						</div>

						<div className="mb-3">
							<label className="form-label">Danh mục cha</label>

							<select
								className="form-select"
								value={parentId}
								disabled={parentsQuery.isPending || parentsQuery.isError}
								onChange={(e) => setParentId(e.target.value)}
							>
								<option value="">Không có danh mục cha</option>

								{parentsQuery.data
									?.filter((category) => category.id !== editingCategory?.id)
									.map((category) => (
										<option
											key={category.id}
											value={String(category.id)}
											disabled={
												!category.isActive && String(category.id) !== parentId
											}
										>
											{category.name}
											{!category.isActive ? " (Vô hiệu hóa)" : ""}
										</option>
									))}
							</select>

							{parentsQuery.isError && (
								<small className="text-danger">
									Không thể tải danh mục cha.
								</small>
							)}
						</div>

						<div className="mb-3">
							<label className="form-label">Nhóm Mix & Match</label>

							<select
								className="form-select"
								value={mixMatchGroup}
								onChange={(e) =>
									setMixMatchGroup(e.target.value as MixMatchGroup)
								}
							>
								{Object.entries(mixMatchGroups).map(([value, label]) => (
									<option key={value} value={value}>
										{label}
									</option>
								))}
							</select>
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

						<Button
							type="submit"
							disabled={
								saveMutation.isPending ||
								!name.trim() ||
								parentsQuery.isPending ||
								parentsQuery.isError
							}
						>
							{saveMutation.isPending ? "Đang lưu..." : "Lưu danh mục"}
						</Button>
					</Modal.Footer>
				</form>
			</Modal>
		</div>
	);
};
