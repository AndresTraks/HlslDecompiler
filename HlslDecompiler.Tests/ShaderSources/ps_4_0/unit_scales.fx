float rotationDegrees;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float4 color : COLOR;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = i.texcoord.x * rotationDegrees;
	return float4(log10(i.color.w + 1) * cos(radians(t0)), log10(i.color.w + 1) * sin(radians(t0)), degrees(-0.0174532924 * t0 + i.texcoord.y), log10(i.color.x) * i.color.y);
}
