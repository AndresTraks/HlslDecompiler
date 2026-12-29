float4 a;
int n;

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	float t0 = 0;
	for (int i = 0; i < n; i++) {
		t0 += texcoord.x;
	}
	clip(t0);
	return a;
}
