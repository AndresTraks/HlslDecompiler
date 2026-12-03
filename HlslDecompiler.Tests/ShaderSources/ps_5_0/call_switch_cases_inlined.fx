struct PS_IN
{
	float4 color : COLOR;
	nointerpolation int mode : MODE;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0;
	switch (i.mode) {
		case 0:
			t0 = 2 * i.color;
			break;
		case 1:
			t0 = i.color.wzyx;
			break;
		default:
			t0 = 1 - i.color;
			break;
	}
	return t0;
}
