interface IShade
{
	float4 F0(float4 color);
};

class Soft : IShade
{
	float4 F0(float4 color)
	{
		float4 t0 = saturate(2 * color);
		return 0.5 * color + t0 * t0;
	}
};

class Hard : IShade
{
	float4 F0(float4 color)
	{
		return color.x > 0.5 ? color * color : sqrt(abs(color));
	}
};

IShade g_shade;

float4 main(float4 color : COLOR) : SV_Target
{
	return 2 * g_shade.F0(color);
}
