struct struct1
{
	float4x4 world;
	row_major float4x3 bone;
	float4 tint;
};

struct1 g_Xform;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = mul(texcoord, g_Xform.world);
	return float4(t0.xyz + mul(texcoord, g_Xform.bone) + g_Xform.tint.xyz, t0.w + g_Xform.tint.w + 1);
}
