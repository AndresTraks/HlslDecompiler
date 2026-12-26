float4 march;

SamplerState samp;
Texture3D volume;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 texcoord[2] : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t0 = normalize(i.texcoord[1]);
	float3 t1 = 0;
	float3 t2 = i.texcoord[0];
	float t3 = 0;
	[loop]
	for (int t4 = 0; t4 < 32; t4++) {
		float t5 = volume.SampleLevel(samp, t2, 0).x;
		float t6 = t5 * march.y;
		float t7 = t6 * (1 - t3);
		t1 += t7 * march.z;
		t3 = lerp(t3, 1, t6);
		if (march.w < t3) {
			break;
		}
		t2 += t0 * march.x;
	}
	return float4(t1, t3);
}
