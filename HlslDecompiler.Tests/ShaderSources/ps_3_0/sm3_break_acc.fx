float4 k;
sampler2D source;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float3 t0 = 0;
	float2 t1 = texcoord;
	[loop]
	for (int i = 0; i < 8; i++) {
		t0 += tex2Dlod(source, float4(t1, 0, 0)).xyz * k.x;
		if (k.y < t0.x) {
			break;
		}
		t1 += k.zw;
	}
	return float4(t0, 1);
}
