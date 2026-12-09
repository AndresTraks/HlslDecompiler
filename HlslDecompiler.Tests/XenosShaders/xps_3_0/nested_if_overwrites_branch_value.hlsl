float4 stepPerIteration : register(c30) = 0;
float4 activeLimitsUV : register(c41) = 0;
float4 wrapOriginOffset : register(c44) = 0;
sampler2D second;
sampler2D first;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	float t1 = step(texcoord.x, activeLimitsUV.z);
	if (((t1 == 0 ? 1.0 : 0.0) == 0 ? 1.0 : 0.0) != 0) {
		t0 = tex2D(first, texcoord).yxzw;
		if ((step(texcoord.x, activeLimitsUV.w) == 0 ? 0.0 : 1.0) != 0) {
			t0 = float4(tex2D(second, texcoord).xyz, 1);
		} else {
			t0.w = t0.x >= 0 ? t0.w : -20;
		}
	}
	float t2 = t0.w >= 0 ? 1 : 0;
	if ((t1 == 0 ? 0.0 : 1.0) != 0) {
		if (t2 != 0) {
			float3 t3 = t0.yxz + stepPerIteration.xyz;
			t0.xyz = t3.yxz >= 0 ? t3.yxz : 1 + stepPerIteration.yxz + t0.xyz;
			float t4 = t0.x - wrapOriginOffset.y;
			t0.w = t4 >= 0 ? t4 : t0.x + 1 - wrapOriginOffset.y;
		}
	}
	return t0.yxzw;
}
