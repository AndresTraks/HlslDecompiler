float4 a;

struct PS_IN
{
	float4 texcoord : TEXCOORD;
	float4 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = i.texcoord - i.texcoord1;
	return float4(a.x / length(t0.xy), a.x / length(t0.zw), t0.y * t0.z - t0.x * t0.w, 1);
}
