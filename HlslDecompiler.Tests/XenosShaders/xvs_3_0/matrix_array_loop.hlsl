int n : register(i0);
float4x4 m[4];

float4 main(float4 position : POSITION) : POSITION
{
	float4 t0 = float4(position.xyz, abs(position.x) >= 0 ? 0 : 1);
	float t1 = position.w;
	[loop]
	for (int i = 0; i < n; i++) {
		float t2 = dot(float4(t1, t0.zxy), transpose(m[t0.w])[1].wzxy);
		float t3 = dot(float4(t1, t0.zxy), transpose(m[t0.w])[2].wzxy);
		float t4 = dot(float4(t1, t0.zxy), transpose(m[t0.w])[3].wzxy);
		t0.x = dot(float4(t1, t0.zxy), transpose(m[t0.w])[0].wzxy);
		t0.w = t0.w + 1;
		t0.y = t2;
		t0.z = t3;
		t1 = t4;
	}
	return float4(t0.xyz, t1);
}
