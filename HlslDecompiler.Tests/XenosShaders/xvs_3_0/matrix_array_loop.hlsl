int n : register(i0);
float4x4 m[4];

float4 main(float4 position : POSITION) : POSITION
{
	float t0 = abs(position.x) >= 0 ? 0 : 1;
	float t1 = position.w;
	float3 t2 = position.xyz;
	[loop]
	for (int i = 0; i < n; i++) {
		float t3 = dot(float4(t1, t2.zxy), transpose(m[t0])[1].wzxy);
		float t4 = dot(float4(t1, t2.zxy), transpose(m[t0])[2].wzxy);
		float t5 = dot(float4(t1, t2.zxy), transpose(m[t0])[3].wzxy);
		t2.x = dot(float4(t1, t2.zxy), transpose(m[t0])[0].wzxy);
		t0++;
		t2.y = t3;
		t2.z = t4;
		t1 = t5;
	}
	return float4(t2, t1);
}
