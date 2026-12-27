import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { Modal, Button } from "react-bootstrap";
import { isAxiosError } from "axios";

import { adminAIModelApi } from "../api/adminAIModelApi";
import type { components } from "../../../../shared/api/schema";

type AIModel = components["schemas"]["AdminAIModelResponse"];

const getErrorMessage = (error: unknown): string => {
	if (isAxiosError(error)) {
		const message =
			error.response?.data?.detail || error.response?.data?.message;

		if (typeof message === "string") return message;
	}

	return "Thao tác thất bại.";
};

export const AdminAIModelsPage = () => {
	const queryClient = useQueryClient();

	const [showModal, setShowModal] = useState(false);
	const [editingModel, setEditingModel] = useState<AIModel | null>(null);

	const [name, setName] = useState("");
	const [modelCode, setModelCode] = useState("");

	const modelsQuery = useQuery({
		queryKey: ["admin-ai-models"],
		queryFn: adminAIModelApi.getModels,
	});

	const refreshModels = () => {
		queryClient.invalidateQueries({
			queryKey: ["admin-ai-models"],
		});
	};

	const saveMutation = useMutation({
		mutationFn: async () => {
			if (editingModel) {
				return adminAIModelApi.updateModel(String(editingModel.id), {
					name: name.trim(),
				});
			}

			return adminAIModelApi.createModel({
				name: name.trim(),
				modelCode: modelCode.trim(),
			});
		},

		onSuccess: () => {
			refreshModels();
			setShowModal(false);
		},
	});

	const statusMutation = useMutation({
		mutationFn: async (model: AIModel) => {
			const id = String(model.id);

			if (model.isActive) {
				await adminAIModelApi.deactivateModel(id);
			} else {
				await adminAIModelApi.activateModel(id);
			}
		},

		onSuccess: refreshModels,
	});

	const openModal = (model?: AIModel) => {
		saveMutation.reset();

		setEditingModel(model ?? null);
		setName(model?.name ?? "");
		setModelCode(model?.modelCode ?? "");
		setShowModal(true);
	};

	const handleChangeStatus = (model: AIModel) => {
		const message = model.isActive
			? model.isConfiguredForTryOn
				? "Model đang được cấu hình cho AI Try-On. Vô hiệu hóa có thể khiến tính năng thử đồ không hoạt động. Bạn có muốn tiếp tục?"
				: "Bạn có muốn vô hiệu hóa Model này?"
			: "Bạn có muốn kích hoạt Model này?";

		if (window.confirm(message)) {
			statusMutation.mutate(model);
		}
	};

	const models = modelsQuery.data ?? [];

	return (
		<div className="container-fluid p-3">
			<div className="d-flex justify-content-between align-items-center mb-3">
				<h3 className="mb-0">Quản lý AI Model</h3>

				<button className="btn btn-primary" onClick={() => openModal()}>
					<i className="bi bi-plus-lg me-2" />
					Thêm Model
				</button>
			</div>

			{statusMutation.isError && (
				<div className="alert alert-danger">
					{getErrorMessage(statusMutation.error)}
				</div>
			)}

			<div className="card card-outline card-primary">
				<div className="card-header">Danh sách AI Model</div>

				<div className="card-body p-0 table-responsive">
					{modelsQuery.isPending ? (
						<p className="p-3">Đang tải...</p>
					) : modelsQuery.isError ? (
						<p className="p-3 text-danger">Không thể tải danh sách Model.</p>
					) : (
						<table className="table table-hover align-middle mb-0">
							<thead>
								<tr>
									<th>ID</th>
									<th>Tên Model</th>
									<th>Provider</th>
									<th>Model Code</th>
									<th>Cấu hình Try-On</th>
									<th>Trạng thái</th>
									<th>Thao tác</th>
								</tr>
							</thead>

							<tbody>
								{models.map((model) => (
									<tr key={model.id}>
										<td>#{model.id}</td>

										<td className="fw-semibold">{model.name}</td>

										<td>{model.provider}</td>

										<td>
											<code>{model.modelCode}</code>
										</td>

										<td>
											<span
												className={`badge ${
													model.isConfiguredForTryOn
														? "text-bg-primary"
														: "text-bg-secondary"
												}`}
											>
												{model.isConfiguredForTryOn
													? "Đã cấu hình"
													: "Chưa cấu hình"}
											</span>
										</td>

										<td>
											<span
												className={`badge ${
													model.isActive
														? "text-bg-success"
														: "text-bg-secondary"
												}`}
											>
												{model.isActive ? "Hoạt động" : "Vô hiệu hóa"}
											</span>
										</td>

										<td>
											<div className="d-flex gap-2">
												<button
													className="btn btn-sm btn-outline-primary"
													onClick={() => openModal(model)}
												>
													Sửa
												</button>

												<button
													className={`btn btn-sm ${
														model.isActive
															? "btn-outline-danger"
															: "btn-outline-success"
													}`}
													disabled={statusMutation.isPending}
													onClick={() => handleChangeStatus(model)}
												>
													{model.isActive ? "Vô hiệu hóa" : "Kích hoạt"}
												</button>
											</div>
										</td>
									</tr>
								))}

								{!models.length && (
									<tr>
										<td colSpan={7} className="text-center py-4">
											Chưa có AI Model.
										</td>
									</tr>
								)}
							</tbody>
						</table>
					)}
				</div>
			</div>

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

						if (name.trim() && (editingModel || modelCode.trim())) {
							saveMutation.mutate();
						}
					}}
				>
					<Modal.Header closeButton={!saveMutation.isPending}>
						<Modal.Title>
							{editingModel ? "Cập nhật AI Model" : "Thêm AI Model"}
						</Modal.Title>
					</Modal.Header>

					<Modal.Body>
						<div className="mb-3">
							<label className="form-label">Tên Model *</label>

							<input
								className="form-control"
								value={name}
								maxLength={150}
								required
								onChange={(e) => setName(e.target.value)}
							/>
						</div>

						<div className="mb-3">
							<label className="form-label">Provider</label>

							<input
								className="form-control"
								value={editingModel?.provider ?? "OpenRouter"}
								disabled
							/>
						</div>

						<div className="mb-3">
							<label className="form-label">Model Code *</label>

							<input
								className="form-control"
								value={modelCode}
								maxLength={150}
								required
								disabled={!!editingModel}
								placeholder="provider/model-name"
								onChange={(e) => setModelCode(e.target.value)}
							/>

							{editingModel && (
								<small className="text-muted">
									Model Code không thể thay đổi.
								</small>
							)}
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
								(!editingModel && !modelCode.trim())
							}
						>
							{saveMutation.isPending ? "Đang lưu..." : "Lưu Model"}
						</Button>
					</Modal.Footer>
				</form>
			</Modal>
		</div>
	);
};
