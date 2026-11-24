cbuffer C : register(b0)
{
	float4x4 invViewProj;
	float4x4 decalInv;
	uint tile;
	uint tilesPerRow;
	float fadeAngle;
};

SamplerState s;
Texture2D<float> depth;
Texture2D atlas;

struct PS_IN
{
	noperspective float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float2 t1 = float2(2, -2) * i.texcoord + float2(-1, 1);
	int3 t2 = int3((int2)i.sv_position.xy, 0);
	float t3 = dot(transpose(invViewProj)[3], float4(t1, depth.Load(t2).x, 1));
	float t4 = t3 / t3;
	float3 t0 = mul(float4(t1, depth.Load(t2).x, 1), (float4x3)invViewProj) / t3;
	float2 t5 = float2(dot(transpose(decalInv)[0], float4(t0, t4)), dot(transpose(decalInv)[2], float4(t0, t4)));
	if (0.5 - abs(t5.y) < 0 || 0.5 - abs(dot(transpose(decalInv)[1], float4(t0, t4))) < 0 || 0.5 - abs(t5.x) < 0) {
		discard;
	}
	float2 t6 = (t5 + float2((float)(tile % tilesPerRow), (float)(tile / tilesPerRow)) + 0.5) / (float)tilesPerRow;
	float3 t7 = normalize(cross(ddy_coarse(t0), ddx_coarse(t0)));
	return float4(atlas.Sample(s, t6).xyz, saturate((dot(t7, i.normal) - fadeAngle) / (1 - fadeAngle)) * atlas.Sample(s, t6).w);
}
