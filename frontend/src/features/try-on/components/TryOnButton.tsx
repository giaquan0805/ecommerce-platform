import { useState } from "react";
import { Button } from "react-bootstrap";
import { useNavigate, useLocation } from "react-router";
import { BsStars } from "react-icons/bs";

import { useAuth } from "../../auth/context/AuthContext";
import { TryOnModal } from "./TryOnModal";

type TryOnButtonProps = {
	productId: number | string;
	productName: string;
	selectedColor: string;
	garmentImage?: string;
};

export const TryOnButton = ({
	productId,
	productName,
	selectedColor,
	garmentImage,
}: TryOnButtonProps) => {
	const [show, setShow] = useState(false);

	const { isAuthenticated } = useAuth();
	const navigate = useNavigate();
	const location = useLocation();

	const handleOpen = () => {
		if (!isAuthenticated) {
			navigate("/login", {
				state: {
					from: location.pathname + location.search,
				},
			});

			return;
		}

		setShow(true);
	};

	return (
		<div className="product-try-on-action">
			<Button className="product-try-on-button" onClick={handleOpen}>
				<BsStars className="me-2" size={19} />
				AI Thử đồ
			</Button>

			{show && (
				<TryOnModal
					productId={productId}
					productName={productName}
					selectedColor={selectedColor}
					garmentImage={garmentImage}
					onClose={() => setShow(false)}
				/>
			)}
		</div>
	);
};
