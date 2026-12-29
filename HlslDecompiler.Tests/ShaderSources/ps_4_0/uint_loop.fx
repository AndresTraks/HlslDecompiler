uint n;

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	for (uint i = 0; i < n; i++) {
		t0 += texcoord * (float)(i * 4);
	}
	return t0;
}
