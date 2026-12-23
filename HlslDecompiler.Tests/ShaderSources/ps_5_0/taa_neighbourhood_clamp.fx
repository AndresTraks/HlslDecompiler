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
	float3 t3 = cur.Load(int3(t0.xy, 0) + int3(-1, 0, 0)).xyz;
	float3 t4 = float3(dot(t3.xzy, float3(0.25, 0.25, 0.5)), dot(t3.xz, float2(0.5, -0.5)), dot(t3.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t5 = cur.Load(int3(t0.xy, 0) + int3(-1, 1, 0)).xyz;
	float3 t6 = float3(dot(t5.xzy, float3(0.25, 0.25, 0.5)), dot(t5.xz, float2(0.5, -0.5)), dot(t5.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t7 = cur.Load(int3(t0.xy, 0) + int3(0, 1, 0)).xyz;
	float3 t8 = float3(dot(t7.xzy, float3(0.25, 0.25, 0.5)), dot(t7.xz, float2(0.5, -0.5)), dot(t7.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t9 = cur.Load(int3(t0.xy, 0) + int3(1, -1, 0)).xyz;
	float3 t10 = float3(dot(t9.xzy, float3(0.25, 0.25, 0.5)), dot(t9.xz, float2(0.5, -0.5)), dot(t9.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t11 = cur.Load(int3(t0.xy, 0) + int3(1, 0, 0)).xyz;
	float3 t12 = float3(dot(t11.xzy, float3(0.25, 0.25, 0.5)), dot(t11.xz, float2(0.5, -0.5)), dot(t11.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t13 = cur.Load(int3(t0.xy, 0) + int3(1, 1, 0)).xyz;
	float3 t14 = float3(dot(t13.xzy, float3(0.25, 0.25, 0.5)), dot(t13.xz, float2(0.5, -0.5)), dot(t13.xzy, float3(-0.25, -0.25, 0.5)));
	int3 t15 = int3(t0.xy - 1, 0);
	float3 t16 = cur.Load(int3(t0.x, t15.y, 0)).xyz;
	float3 t17 = float3(dot(t16.xzy, float3(0.25, 0.25, 0.5)), dot(t16.xz, float2(0.5, -0.5)), dot(t16.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t18 = cur.Load(t0).xyz;
	float3 t19 = float3(dot(t18.xzy, float3(0.25, 0.25, 0.5)), dot(t18.xz, float2(0.5, -0.5)), dot(t18.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t20 = cur.Load(t15).xyz;
	float3 t21 = float3(dot(t20.xzy, float3(0.25, 0.25, 0.5)), dot(t20.xz, float2(0.5, -0.5)), dot(t20.xzy, float3(-0.25, -0.25, 0.5)));
	float3 t22 = hist.SampleLevel(lin, t1, 0).xyz;
	float3 t23 = lerp(clamp(float3(dot(t22.xzy, float3(0.25, 0.25, 0.5)), dot(t22.xz, float2(0.5, -0.5)), dot(t22.xzy, float3(-0.25, -0.25, 0.5))), min(t14, min(t8, min(t6, min(t12, min(t19, min(t4, min(t10, min(t17, min(t21, 1000000000))))))))), max(t14, max(t8, max(t6, max(t12, max(t19, max(t4, max(t10, max(t17, max(t21, -1000000000)))))))))), t19, t2);
	return float4(t23.x + t23.y - t23.z, t23.x + t23.z, t23.x - t23.y - t23.z, 1);
}
