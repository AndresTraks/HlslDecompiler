int n : register(i0);
float4x4 m[4];

float4 main(float4 position : POSITION) : POSITION
{
	float t0 = position.w;
	float3 t1 = position.xyz;
	float t2 = 0;
	[loop]
	for (int i = 0; i < n; i++) {
		float t3 = dot(float4(t0, t1.zxy), transpose(m[t2])[1].wzxy);
		float t4 = dot(float4(t0, t1.zxy), transpose(m[t2])[2].wzxy);
		float t5 = dot(float4(t0, t1.zxy), transpose(m[t2])[3].wzxy);
		t1.x = dot(float4(t0, t1.zxy), transpose(m[t2])[0].wzxy);
		t2++;
		t1.y = t3;
		t1.z = t4;
		t0 = t5;
	}
	return float4(t1, t0);
}
