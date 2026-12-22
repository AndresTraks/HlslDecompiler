float3 c0;
float3 c1;

float4 main(float3 texcoord : TEXCOORD) : COLOR
{
	float t0 = 0;
	float3 t1 = 0;
	[loop]
	for (int i = 0; i < 2; i++) {
		float3 t2;
		[branch]
		if (t0 != 0) {
			t2 = c1;
		} else {
			t2 = c0;
		}
		t0++;
		t1.x += t2.x * texcoord.x;
		t1.yz += t2.yz * texcoord.yz;
	}
	return float4(t1, 1);
}
