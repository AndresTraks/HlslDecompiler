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
	float4 t0 = mul(float4(float2(2, -2) * i.texcoord + float2(-1, 1), depth.Load(int3((int2)i.sv_position.xy, 0)).x, 1), invViewProj);
	float4 t1 = t0 / t0.w;
	float2 t2 = float2(dot(t1, transpose(decalInv)[0]), dot(t1, transpose(decalInv)[2]));
	if (abs(dot(t1, transpose(decalInv)[1])) > 0.5 || abs(t2.x) > 0.5 || abs(t2.y) > 0.5) {
		discard;
	}
	float2 t3 = (t2 + float2((float)(tile % tilesPerRow), (float)(tile / tilesPerRow)) + 0.5) / (float)tilesPerRow;
	float3 t4 = normalize(cross(ddy(t1.xyz), ddx(t1.xyz)));
	return float4(atlas.Sample(s, t3).xyz, saturate((dot(t4, i.normal) - fadeAngle) / (1 - fadeAngle)) * atlas.Sample(s, t3).w);
}
