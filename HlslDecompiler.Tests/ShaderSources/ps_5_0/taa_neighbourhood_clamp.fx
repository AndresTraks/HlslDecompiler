cbuffer C : register(b0)
{
	float2 texel;
	float blend;
};

SamplerState lin;
Texture2D cur;
Texture2D hist;
Texture2D<float2> vel;

struct PS_IN
{
	noperspective float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	int3 t0 = int3((int2)i.sv_position.xy, 0);
	float2 t1 = i.texcoord - vel.Load(t0).xy;
	float t2 = any(abs(t1 - 0.5) > 0.5) ? 1 : blend;
	int3 t3 = int3(t0.xy - 1, 0);
	float3 t4 = cur.Load(int3(t0.x, t3.y, 0)).xyz;
	float3 t5 = float3(dot(t4.xzy, float3(0.25, 0.25, 0.5)), dot(t4.xz, float2(0.5, -0.5)), dot(t4.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t6 = cur.Load(int3(t0.xy, 0) + int3(-1, 0, 0)).xyz;
	float3 t7 = float3(dot(t6.xzy, float3(0.25, 0.25, 0.5)), dot(t6.xz, float2(0.5, -0.5)), dot(t6.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t8 = cur.Load(int3(t0.xy, 0) + int3(-1, 1, 0)).xyz;
	float3 t9 = float3(dot(t8.xzy, float3(0.25, 0.25, 0.5)), dot(t8.xz, float2(0.5, -0.5)), dot(t8.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t10 = cur.Load(int3(t0.xy, 0) + int3(0, 1, 0)).xyz;
	float3 t11 = float3(dot(t10.xzy, float3(0.25, 0.25, 0.5)), dot(t10.xz, float2(0.5, -0.5)), dot(t10.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t12 = cur.Load(int3(t0.xy, 0) + int3(1, -1, 0)).xyz;
	float3 t13 = float3(dot(t12.xzy, float3(0.25, 0.25, 0.5)), dot(t12.xz, float2(0.5, -0.5)), dot(t12.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t14 = cur.Load(int3(t0.xy, 0) + int3(1, 0, 0)).xyz;
	float3 t15 = float3(dot(t14.xzy, float3(0.25, 0.25, 0.5)), dot(t14.xz, float2(0.5, -0.5)), dot(t14.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t16 = cur.Load(int3(t0.xy, 0) + int3(1, 1, 0)).xyz;
	float3 t17 = float3(dot(t16.xzy, float3(0.25, 0.25, 0.5)), dot(t16.xz, float2(0.5, -0.5)), dot(t16.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t18 = cur.Load(t0).xyz;
	float3 t19 = float3(dot(t18.xzy, float3(0.25, 0.25, 0.5)), dot(t18.xz, float2(0.5, -0.5)), dot(t18.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t20 = cur.Load(t3).xyz;
	float3 t21 = float3(dot(t20.xzy, float3(0.25, 0.25, 0.5)), dot(t20.xz, float2(0.5, -0.5)), dot(t20.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t22 = hist.SampleLevel(lin, t1, 0).xyz;
	float3 t23 = lerp(clamp(float3(dot(t22.xzy, float3(0.25, 0.25, 0.5)), dot(t22.xz, float2(0.5, -0.5)), dot(t22.xzy, float3(-0.25, -0.25, 0.5))), min(t17, min(t11, min(t9, min(t15, min(t19, min(t7, min(t13, min(t5, min(t21, 1000000000))))))))), max(t17, max(t11, max(t9, max(t15, max(t19, max(t7, max(t13, max(t5, max(t21, -1000000000)))))))))), t19, t2);
	return float4(t23.x + t23.y - t23.z, t23.x + t23.z, t23.x - t23.y - t23.z, 1);
}
