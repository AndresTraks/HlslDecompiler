Texture2DMS<float4, 4> scene;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	int2 t0 = (int2)sv_position.xy;
	float4 t1 = 0;
	[unroll]
	for (int i = 0; i < 4; i++) {
		float4 t2 = scene.Load(t0, i);
		float t3 = max(t2.x, max(t2.y, t2.z)) + 1;
		t1 += t2 / t3;
	}
	float4 t4 = 0.25 * t1;
	float t5 = 1 - max(t4.x, max(t4.y, t4.z));
	return t4 / t5;
}
