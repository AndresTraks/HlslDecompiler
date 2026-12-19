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
	float4 t1 = mul(float4(float2(2, -2) * i.texcoord + float2(-1, 1), depth.Load(int3((int2)i.sv_position.xy, 0)).x, 1), invViewProj);
	float4 t2 = t1 / t1.w;
	float3 t0 = t2.xyz;
	float2 t3 = float2(dot(float4(t0, t2.w), transpose(decalInv)[0]), dot(float4(t0, t2.w), transpose(decalInv)[2]));
	if (abs(dot(float4(t0, t2.w), transpose(decalInv)[1])) > 0.5 || abs(t3.x) > 0.5 || abs(t3.y) > 0.5) {
		discard;
	}
	float2 t4 = (t3 + float2((float)(tile % tilesPerRow), (float)(tile / tilesPerRow)) + 0.5) / (float)tilesPerRow;
	float3 t5 = normalize(cross(ddy_coarse(t0), ddx_coarse(t0)));
	return float4(atlas.Sample(s, t4).xyz, saturate((dot(t5, i.normal) - fadeAngle) / (1 - fadeAngle)) * atlas.Sample(s, t4).w);
}
