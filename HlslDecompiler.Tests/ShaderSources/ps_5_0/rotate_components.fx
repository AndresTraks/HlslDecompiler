float4 v;
int n;

float4 main() : SV_Target
{
	float3 t0 = v.xyz;
	for (int i = 0; i < n; i++) {
		t0 = 1.5 * t0.yzx;
	}
	return float4(t0, v.w);
}
