float4 k;

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	int t0 = (int)k.y;
	float4 t1 = texcoord * k.x;
	for (int i = 1; i < t0; i++) {
		t1 += texcoord * k.x;
	}
	return t1;
}
