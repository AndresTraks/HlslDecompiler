cbuffer C : register(b0)
{
	float focus;
};

Texture2DMS<float4, 8> scene;
Texture2DMS<float, 8> depth;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	int2 t0 = (int2)sv_position.xy;
	float3 t1 = 0;
	float t2 = 0;
	[unroll]
	for (int i = 0; i < 8; i++) {
		float t3 = max(1 - abs(depth.Load(t0, i) - focus), 0);
		t1 += scene.Load(t0, i).xyz * t3;
		t2 += t3;
	}
	return float4(t1 / max(t2, 0.0000999999975), 1);
}
