float4 main(float4 c : C) : SV_Target
{
	float4 t0;
	switch (asuint(c.w) >> 30) {
		case 0:
			t0 = c;
			break;
		case 1:
			t0 = 2 * c;
			break;
		case 2:
			t0 = asfloat(asint(c) ^ -2147483648);
			break;
		default:
			t0 = 1;
			break;
	}
	return t0;
}
