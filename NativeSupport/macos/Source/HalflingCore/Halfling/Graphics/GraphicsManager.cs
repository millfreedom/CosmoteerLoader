using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Windows;
using HalflingCore.Properties;

namespace Halfling.Graphics;

/// <summary>
/// The base class for creating Textures and GraphicsArrays and for rendering primitives to the screen.
/// </summary>
public abstract class GraphicsManager : IDisposable
{
	/// <summary>
	/// Implements IDisposable such that calling Dispose calls GraphicsManager.EndDraw().
	/// </summary>
	public class DrawEnder : IDisposable
	{
		private readonly GraphicsManager _gfx;

		public DrawEnder(GraphicsManager gfx)
		{
			if (gfx == null)
			{
				throw new ArgumentNullException("gfx");
			}
			_gfx = gfx;
		}

		/// <summary>
		/// Calls GraphicsManager.EndDraw().
		/// </summary>
		public void Dispose()
		{
			_gfx.EndDraw();
		}
	}

	/// <summary>
	/// Implements IDisposable such that calling Dispose calls GraphicsManager.PopTransform().
	/// </summary>
	public class TransformPopper : IDisposable
	{
		private readonly GraphicsManager _gfx;

		public TransformPopper(GraphicsManager gfx)
		{
			if (gfx == null)
			{
				throw new ArgumentNullException("gfx");
			}
			_gfx = gfx;
		}

		/// <summary>
		/// Calls GraphicsManager.PopTransform().
		/// </summary>
		public void Dispose()
		{
			_gfx.PopTransform();
		}
	}

	/// <summary>
	/// Implements IDisposable such that calling Dispose calls GraphicsManager.PopClipper().
	/// </summary>
	public class ClipperPopper : IDisposable
	{
		private readonly GraphicsManager _gfx;

		public ClipperPopper(GraphicsManager gfx)
		{
			if (gfx == null)
			{
				throw new ArgumentNullException("gfx");
			}
			_gfx = gfx;
		}

		/// <summary>
		/// Calls GraphicsManager.PopClipper().
		/// </summary>
		public void Dispose()
		{
			_gfx.PopClipper();
		}
	}

	/// <summary>
	/// Implements IDisposable such that calling Dispose calls GraphicsManager.PopViewport().
	/// </summary>
	public class ViewportPopper : IDisposable
	{
		private readonly GraphicsManager _gfx;

		public ViewportPopper(GraphicsManager gfx)
		{
			if (gfx == null)
			{
				throw new ArgumentNullException("gfx");
			}
			_gfx = gfx;
		}

		/// <summary>
		/// Calls GraphicsManager.PopViewport().
		/// </summary>
		public void Dispose()
		{
			_gfx.PopViewport();
		}
	}

	/// <summary>
	/// Implements IDisposable such that calling Dispose calls GraphicsManager.PopRenderTarget().
	/// </summary>
	public class RenderTargetPopper : IDisposable
	{
		private readonly GraphicsManager _gfx;

		public RenderTargetPopper(GraphicsManager gfx)
		{
			if (gfx == null)
			{
				throw new ArgumentNullException("gfx");
			}
			_gfx = gfx;
		}

		/// <summary>
		/// Calls GraphicsManager.PopRenderTarget().
		/// </summary>
		public void Dispose()
		{
			_gfx.PopRenderTarget();
		}
	}

	/// <summary>
	/// Enumerates the changeable properties in a RenderState.
	/// </summary>
	protected enum RenderStateProperty
	{
		Shader,
		Viewport,
		Clipper,
		RenderTarget,
		TargetBlendMode,
		DepthBufferMode,
		StencilBufferMode,
		ChannelWriteMask
	}

	/// <summary>
	/// Stores a list of shader constants of a given type.
	/// </summary>
	private class ConstantList<T>
	{
		private T?[] _array = new T[100];

		public T? this[ShaderConstantID id]
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get
			{
				uint index = id;
				if (index < _array.Length)
				{
					return _array[index];
				}
				return default;
			}
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				uint index = id;
				if (index >= _array.Length)
				{
					EnlargeToFit(index + 1);
				}
				_array[index] = value;
			}
		}

		/// <summary>
		/// Gets the maximum index that might possible hold a meaningful shader constant.
		/// </summary>
		public int MaxIndex => _array.Length - 1;

		private void EnlargeToFit(uint neededSize)
		{
			neededSize *= 2;
			T[] newArray = new T[neededSize];
			_array.CopyTo(newArray, 0);
			_array = newArray;
		}
	}

	private Shader _nonNullShader;

	protected readonly DrawEnder _drawEnder;

	private readonly Stack<Matrix> _transformStack = new Stack<Matrix>();

	private readonly TransformPopper _transformPopper;

	private readonly Stack<IntRect?> _clipperStack = new Stack<IntRect?>();

	private readonly ClipperPopper _clipperPopper;

	private readonly Stack<IntRect?> _viewportStack = new Stack<IntRect?>();

	private readonly ViewportPopper _viewportPopper;

	private readonly Stack<RenderTarget?> _rtStack = new Stack<RenderTarget>();

	private readonly RenderTargetPopper _rtPopper;

	private readonly ConstantList<bool> _boolConstants = new ConstantList<bool>();

	private readonly ConstantList<int> _intConstants = new ConstantList<int>();

	private readonly ConstantList<float> _floatConstants = new ConstantList<float>();

	private readonly ConstantList<Vector2> _vector2DConstants = new ConstantList<Vector2>();

	private readonly ConstantList<Vector3> _vector3DConstants = new ConstantList<Vector3>();

	private readonly ConstantList<Vector4> _vector4DConstants = new ConstantList<Vector4>();

	private readonly ConstantList<Color> _colorConstants = new ConstantList<Color>();

	private readonly ConstantList<Matrix> _Vector4x4Constants = new ConstantList<Matrix>();

	private readonly ConstantList<Texture> _textureConstants = new ConstantList<Texture>();

	private bool _suppressConstantRefreshing;

	/// <summary>
	/// Gets the window to which this GraphicsManager renders.
	/// </summary>
	public Window Window { get; }

	/// <summary>
	/// Gets whether graphics can currently be rendered.
	/// </summary>
	public abstract bool CanRender { get; }

	/// <summary>
	/// Gets the size of the current render target, or the size of the screen if the render target is null.
	/// </summary>
	public IntVector2 CurrentRenderSize => RenderTarget?.ActualSize ?? Window.Size;

	/// <summary>
	/// Gets the size of the current viewport area, or CurrentRenderSize of the viewport is null.
	/// </summary>
	public IntVector2 CurrentViewportSize => Viewport?.Size ?? CurrentRenderSize;

	/// <summary>
	/// Gets the default shader that is used when the Shader property is set to null.
	/// </summary>
	public Shader DefaultShader { get; private set; }

	/// <summary>
	/// Gets or sets the vertex and pixel Shader to use when rendering.
	/// If set to null, the DefaultShader will be used.
	/// By convention the value of this property does not need to be restored after changing.
	/// </summary>
	public Shader? Shader
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				_nonNullShader = value ?? DefaultShader;
				OnStateChanged(RenderStateProperty.Shader);
				if (!_suppressConstantRefreshing)
				{
					RefreshShaderConstants();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the Texture used to render objects to the screen.
	/// Getting and setting this property is equivalent to getting and setting the "_texture" Sampler2D shader constant.
	/// By convention the value of this property does not need to be restored after changing.
	/// </summary>
	public Texture? Texture
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return GetTexture(BuiltinShaderConstantIDs.Texture);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			SetTexture(BuiltinShaderConstantIDs.Texture, value);
		}
	}

	/// <summary>
	/// Gets or sets the Color used to render objects to the screen.
	/// Getting and setting this property is equivalent to getting and setting the "_color" Vector4 shader constant.
	/// By convention the value of this property does not need to be restored after changing.
	/// </summary>
	public Color Color
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return GetColor(BuiltinShaderConstantIDs.Color);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			SetColor(BuiltinShaderConstantIDs.Color, value);
		}
	}

	/// <summary>
	/// Gets or sets the matrix used to transform vertices into screen space.
	/// Setting this property will set the "_transform" Vector4x4 shader constant.
	/// By convention the value of this property must be restored after changing.
	/// </summary>
	public unsafe Matrix Transform
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return GetMatrix(BuiltinShaderConstantIDs.Transform);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			SetMatrix(BuiltinShaderConstantIDs.Transform, &value);
		}
	}

	/// <summary>
	/// Gets the transform at the top of the transform stack, or the identity matrix if the transform stack is empty.
	/// </summary>
	public Matrix BaseTransform
	{
		get
		{
			if (_transformStack.Count <= 0)
			{
				return Matrix.Identity;
			}
			return _transformStack.Peek();
		}
	}

	/// <summary>
	/// Gets or sets the pixel rectangle on the current RenderTarget (or the window if RenderTarget is null)
	/// onto which graphics will be rendered. Post-transformation coordinates in the range (-1,-1)-&gt;(1,1) will be mapped
	/// to this rect. If null, the entire current render target will be used.
	/// By convention the value of this property must be restored after changing.
	/// </summary>
	public IntRect? Viewport
	{
		get;
		set
		{
			IntRect? intRect = field;
			IntRect? intRect2 = value;
			if (intRect.HasValue != intRect2.HasValue || (intRect.HasValue && intRect.GetValueOrDefault() != intRect2.GetValueOrDefault()))
			{
				field = value;
				OnStateChanged(RenderStateProperty.Viewport);
			}
		}
	}

	/// <summary>
	/// Gets or sets a pixel rectangle (relative to the top-left of the current Viewport, if any)
	/// outside of which no pixels will be rendered.
	/// By convention the value of this property must be restored after changing.
	/// </summary>
	public IntRect? Clipper
	{
		get;
		set
		{
			IntRect? intRect = field;
			IntRect? intRect2 = value;
			if (intRect.HasValue != intRect2.HasValue || (intRect.HasValue && intRect.GetValueOrDefault() != intRect2.GetValueOrDefault()))
			{
				field = value;
				OnStateChanged(RenderStateProperty.Clipper);
			}
		}
	}

	/// <summary>
	/// Gets the clipper at the top of the clipper stack, or null if the clipper stack is empty.
	/// </summary>
	public IntRect? BaseClipper
	{
		get
		{
			if (_clipperStack.Count <= 0)
			{
				return null;
			}
			return _clipperStack.Peek();
		}
	}

	/// <summary>
	/// Gets or sets the RenderTarget texture onto which graphics will be rendered.
	/// If null, graphics will be rendered directly onto the window.
	/// By convention the value of this property must be restored after changing.
	/// </summary>
	public RenderTarget? RenderTarget
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				OnStateChanged(RenderStateProperty.RenderTarget);
			}
		}
	}

	/// <summary>
	/// Gets the RenderTarget at the top of the render target stack, or null if the render target stack is empty.
	/// </summary>
	public RenderTarget? BaseRenderTarget
	{
		get
		{
			if (_rtStack.Count <= 0)
			{
				return null;
			}
			return _rtStack.Peek();
		}
	}

	/// <summary>
	/// Gets or sets how rendered pixels will be combined with existing pixels (on the current RenderTarget,
	/// or the window if the RenderTarget is null).
	/// By convention the value of this property does not need to be restored after changing.
	/// </summary>
	public TargetBlendMode TargetBlendMode
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				OnStateChanged(RenderStateProperty.TargetBlendMode);
			}
		}
	} = TargetBlendMode.AlphaBlend;

	/// <summary>
	/// Gets or sets the behavior of the depth buffer of the current RenderTarget
	/// (or of the window if RenderTarget is null).
	/// The depth buffer is disabled by default.
	/// By convention the value of this property must be restored after changing.
	/// </summary>
	public DepthBufferMode DepthBufferMode
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				OnStateChanged(RenderStateProperty.DepthBufferMode);
			}
		}
	} = DepthBufferMode.Disabled;

	/// <summary>
	/// Gets or sets the behavior of the stencil buffer of the current RenderTarget
	/// (or of the window if RenderTarget is null).
	/// The stencil buffer is disabled by default.
	/// By convention the value of this property must be restored after changing.
	/// </summary>
	public StencilBufferMode StencilBufferMode
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				OnStateChanged(RenderStateProperty.StencilBufferMode);
			}
		}
	} = StencilBufferMode.Disabled;

	/// <summary>
	/// Gets or sets a set of flags indicating which color channels will be written during rendering.
	/// The default is all channels.
	/// By convention the value of this property must be restored after changing.
	/// </summary>
	public ChannelMask ChannelWriteMask
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				OnStateChanged(RenderStateProperty.ChannelWriteMask);
			}
		}
	} = ChannelMask.All;

	/// <summary>
	/// Gets the component that creates and loads textures.
	/// </summary>
	public abstract TextureFactory Textures { get; }

	/// <summary>
	/// Gets the component that creates and loads vertex and pixel shaders.
	/// </summary>
	public abstract ShaderFactory Shaders { get; }

	/// <summary>
	/// Gets the component that creates and loads fonts.
	/// </summary>
	public abstract FontFactory Fonts { get; }

	/// <summary>
	/// Gets an object that provides information about the capabilities of the underlying graphics hardware.
	/// </summary>
	public abstract GraphicsCapabilities Capabilities { get; }

	/// <summary>
	/// Initializes the base GraphicsManager class.
	/// </summary>
	protected GraphicsManager(Window win)
	{
		Window = win;
		_drawEnder = new DrawEnder(this);
		_transformPopper = new TransformPopper(this);
		_clipperPopper = new ClipperPopper(this);
		_viewportPopper = new ViewportPopper(this);
		_rtPopper = new RenderTargetPopper(this);
	}

	/// <summary>
	/// Creates and initializes the DefaultShader.
	/// This should be called after the extending class during construction.
	/// </summary>
	protected void InitDefaultShader()
	{
		DefaultShader = Shaders.Create(Resources.DefaultShader);
		DefaultShader.DebugName = "DefaultShader";
		Shader = DefaultShader;
		Texture = null;
		Color = Color.White;
		Transform = Matrix.Identity;
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this GraphicsManager.
	/// This will also Dispose() any resources created by this GraphicsManager as requested by the application.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this GraphicsManager.
	/// This will also Dispose() any resources created by this GraphicsManager as requested by the application.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
	}

	/// <summary>
	/// Ensures the manager's internal graphics buffers are unmapped.
	/// Should be followed by a call to <see cref="M:Halfling.Graphics.GraphicsManager.RemapBuffers" />.
	/// </summary>
	public abstract void UnmapBuffers();

	/// <summary>
	/// Ensures the manager's internal graphics buffers are remapped.
	/// Should be called following <see cref="M:Halfling.Graphics.GraphicsManager.UnmapBuffers" />.
	/// </summary>
	public abstract void RemapBuffers();

	/// <summary>
	/// Must be called once every frame when rendering begins.
	/// </summary>
	public abstract DrawEnder BeginDraw();

	/// <summary>
	/// Must be called once every frame when rendering ends.
	/// </summary>
	public abstract void EndDraw();

	/// <summary>
	/// Draws the specified primitive to the current RenderTarget, or directly to the window if RenderTarget is null.
	/// The primitive type must be a struct that is marked the [CustomPrimitive] and [VertexField] attributes.
	/// </summary>
	/// <param name="primitive">This parameter is passed by reference for performance reasons only. It will not be modified.</param>
	public abstract void Draw<T>(in T primitive) where T : unmanaged;

	/// <summary>
	/// Draws the specified range of primitives in the specified GraphicsArray to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// The primitive type must be a struct that is marked the [CustomPrimitive] and [VertexField] attributes.
	/// </summary>
	public abstract void Draw<T>(GraphicsArray<T> array, int start, int count) where T : unmanaged;

	/// <summary>
	/// Draws all of the primitives in the specified GraphicsArray to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// The primitive type must be a struct that is marked the [CustomPrimitive] and [VertexField] attributes.
	/// </summary>
	public void Draw<T>(GraphicsArray<T> array) where T : unmanaged
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		Draw(array, 0, array.Size);
	}

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public abstract void DrawInterleaved<T1, T2>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, int start, int count) where T1 : unmanaged where T2 : unmanaged;

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public abstract void DrawInterleaved<T1, T2, T3>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, GraphicsArray<T3> array3, int start, int count) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged;

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public abstract void DrawInterleaved<T1, T2, T3, T4>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, GraphicsArray<T3> array3, GraphicsArray<T4> array4, int start, int count) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged;

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public abstract void DrawInterleaved<T1, T2, T3, T4, T5>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, GraphicsArray<T3> array3, GraphicsArray<T4> array4, GraphicsArray<T5> array5, int start, int count) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged;

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public abstract void DrawInterleaved<T1, T2, T3, T4, T5, T6>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, GraphicsArray<T3> array3, GraphicsArray<T4> array4, GraphicsArray<T5> array5, GraphicsArray<T6> array6, int start, int count) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged;

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public abstract void DrawInterleaved<T1, T2, T3, T4, T5, T6, T7>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, GraphicsArray<T3> array3, GraphicsArray<T4> array4, GraphicsArray<T5> array5, GraphicsArray<T6> array6, GraphicsArray<T7> array7, int start, int count) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged;

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public abstract void DrawInterleaved<T1, T2, T3, T4, T5, T6, T7, T8>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, GraphicsArray<T3> array3, GraphicsArray<T4> array4, GraphicsArray<T5> array5, GraphicsArray<T6> array6, GraphicsArray<T7> array7, GraphicsArray<T8> array8, int start, int count) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged;

	/// <summary>
	/// Draws the specified IRenderable object to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// </summary>
	public void Draw(IRenderable obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		obj.Draw(this);
	}

	/// <summary>
	/// Clears the color, depth, and stencil buffers of the current RenderTarget (or the window if
	/// RenderTarget is null) to black, 1.0, and 0, respectively. If a Viewport is set, only those
	/// pixels inside the current Viewport rectangle will be cleared. If a Clipper is set, only those
	/// pixels inside the current Clipper rectangle will be cleared.
	/// </summary>
	public void Clear()
	{
		Clear(Color.Black, 1f, 0);
	}

	/// <summary>
	/// Clears the color, depth, and/or stencil buffers of the current RenderTarget (or the window if
	/// RenderTarget is null). If a Viewport is set, only those
	/// pixels inside the current Viewport rectangle will be cleared. If a Clipper is set, only those
	/// pixels inside the current Clipper rectangle will be cleared.
	/// </summary>
	/// <param name="color">The color to which the pixels in the depth buffer should be set, or null to not clear the color buffer.</param>
	/// <param name="depth">The value to which the pixels in the depth buffer should be set, or null to not clear the depth buffer. Typically, this is 1.0f.</param>
	/// <param name="stencil">The value to which the pixels in the stencil buffer should be set, or null to not clear the stencil buffer. Typically, this is 0.</param>
	public abstract void Clear(Color? color, float? depth, byte? stencil);

	/// <summary>
	/// Pushes the current Transform matrix onto the transform stack so that it can be restored by calling PopTransform().
	/// Does not actually modify the current transform.
	/// </summary>
	/// <returns>An object that when disposed (i.e., within a 'using' block) will call PopTransform().</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TransformPopper PushTransform()
	{
		_transformStack.Push(Transform);
		return _transformPopper;
	}

	/// <summary>
	/// Pushes the current Transform matrix onto the transform stack so that it can be restored by calling PopTransform().
	/// Sets the current Transform to the specified Matrix.
	/// </summary>
	/// <returns>An object that when disposed (i.e., within a 'using' block) will call PopTransform().</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TransformPopper PushTransform(Matrix newTransform)
	{
		_transformStack.Push(Transform);
		Transform = newTransform;
		return _transformPopper;
	}

	/// <summary>
	/// Pushes the current Transform matrix onto the transform stack so that it can be restored by calling PopTransform().
	/// Multiplies the current transform with the specified transform.
	/// </summary>
	/// <returns>An object that when disposed (i.e., within a 'using' block) will call PopTransform().</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TransformPopper PushTransformMultiply(Matrix multiplyWith)
	{
		_transformStack.Push(Transform);
		Transform *= multiplyWith;
		return _transformPopper;
	}

	/// <summary>
	/// Pops the most-recently-pushed matrix off of the transform stack and restores the Transform property to that matrix.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void PopTransform()
	{
		Transform = _transformStack.Pop();
	}

	/// <summary>
	/// Pushes the current Clipper onto the clipper stack so that it can be restored by calling PopClipper().
	/// Does not actually modify the current Clipper.
	/// </summary>
	/// <returns>An object that when disposed (i.e., within a 'using' block) will call PopClipper().</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public ClipperPopper PushClipper()
	{
		_clipperStack.Push(Clipper);
		return _clipperPopper;
	}

	/// <summary>
	/// Pushes the current Clipper onto the clipper stack so that it can be restored by calling PopClipper().
	/// Sets the current clipper to the specified rectangle.
	/// </summary>
	/// <returns>An object that when disposed (i.e., within a 'using' block) will call PopClipper().</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public ClipperPopper PushClipper(IntRect? newClipper)
	{
		_clipperStack.Push(Clipper);
		Clipper = newClipper;
		return _clipperPopper;
	}

	/// <summary>
	/// Pushes the current Clipper onto the clipper stack so that it can be restored by calling PopClipper().
	/// Sets the current clipper to the intersection of the current clipper and the specified clipper.
	/// </summary>
	/// <returns>An object that when disposed (i.e., within a 'using' block) will call PopClipper().</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public ClipperPopper PushClipperIntersect(IntRect intersectWith)
	{
		_clipperStack.Push(Clipper);
		if (Clipper.HasValue)
		{
			IntRect result = Clipper.Value.FindIntersection(in intersectWith).GetValueOrDefault(IntRect.Zero);
			Clipper = result;
		}
		else
		{
			Clipper = intersectWith;
		}
		return _clipperPopper;
	}

	/// <summary>
	/// Pops the most-recently-pushed clipper off of the clipper stack and restores the Clipper property to that clipper.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void PopClipper()
	{
		Clipper = _clipperStack.Pop();
	}

	/// <summary>
	/// Pushes the current Viewport onto the viewport stack so that it can be restored by calling PopViewport().
	/// </summary>
	/// <returns>An object that when disposed (i.e., within a 'using' block) will call PopViewport().</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public ViewportPopper PushViewport()
	{
		_viewportStack.Push(Viewport);
		return _viewportPopper;
	}

	/// <summary>
	/// Pushes the current Viewport onto the viewport stack so that it can be restored by calling PopViewport().
	/// Sets the current Viewport to the specified viewport.
	/// </summary>
	/// <returns>An object that when disposed (i.e., within a 'using' block) will call PopViewport().</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public ViewportPopper PushViewport(IntRect? newViewport)
	{
		_viewportStack.Push(Viewport);
		Viewport = newViewport;
		return _viewportPopper;
	}

	/// <summary>
	/// Pops the most-recently-pushed viewport off the viewport stack and restores the Viewport property to that viewport.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void PopViewport()
	{
		Viewport = _viewportStack.Pop();
	}

	/// <summary>
	/// Pushes the current RenderTarget onto the render target stack so that it can be restored by calling PopRenderTarget().
	/// Does not actually modify the current RenderTarget.
	/// </summary>
	/// <returns>An object that when disposed (i.e., within a 'using' block) will call PopRenderTarget().</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public RenderTargetPopper PushRenderTarget()
	{
		_rtStack.Push(RenderTarget);
		return _rtPopper;
	}

	/// <summary>
	/// Pushes the current RenderTarget onto the render target stack so that it can be restored by calling PopRenderTarget().
	/// Sets the current RenderTarget to the specified RenderTarget.
	/// </summary>
	/// <returns>An object that when disposed (i.e., within a 'using' block) will call PopRenderTarget().</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public RenderTargetPopper PushRenderTarget(RenderTarget newRenderTarget)
	{
		_rtStack.Push(RenderTarget);
		RenderTarget = newRenderTarget;
		return _rtPopper;
	}

	/// <summary>
	/// Pops the most-recently-pushed render target off of the render target stack and restores the RenderTarget property to that render target.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void PopRenderTarget()
	{
		RenderTarget = _rtStack.Pop();
	}

	/// <summary>
	/// Updates every shader constant in the specified collection to match the values defined in that collection.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetConstants(ShaderConstantCollection constants)
	{
		if (constants == null)
		{
			throw new ArgumentNullException("constants");
		}
		if (_suppressConstantRefreshing)
		{
			if (constants.BoolConstants.Count > 0)
			{
				foreach (KeyValuePair<ShaderConstantID, bool> kvp in constants.BoolConstants.FastEnumerable)
				{
					_boolConstants[kvp.Key] = kvp.Value;
				}
			}
			if (constants.IntConstants.Count > 0)
			{
				foreach (KeyValuePair<ShaderConstantID, int> kvp2 in constants.IntConstants.FastEnumerable)
				{
					_intConstants[kvp2.Key] = kvp2.Value;
				}
			}
			if (constants.FloatConstants.Count > 0)
			{
				foreach (KeyValuePair<ShaderConstantID, float> kvp3 in constants.FloatConstants.FastEnumerable)
				{
					_floatConstants[kvp3.Key] = kvp3.Value;
				}
			}
			if (constants.Vector2Constants.Count > 0)
			{
				foreach (KeyValuePair<ShaderConstantID, Vector2> kvp4 in constants.Vector2Constants.FastEnumerable)
				{
					_vector2DConstants[kvp4.Key] = kvp4.Value;
				}
			}
			if (constants.Vector3Constants.Count > 0)
			{
				foreach (KeyValuePair<ShaderConstantID, Vector3> kvp5 in constants.Vector3Constants.FastEnumerable)
				{
					_vector3DConstants[kvp5.Key] = kvp5.Value;
				}
			}
			if (constants.Vector4Constants.Count > 0)
			{
				foreach (KeyValuePair<ShaderConstantID, Vector4> kvp6 in constants.Vector4Constants.FastEnumerable)
				{
					_vector4DConstants[kvp6.Key] = kvp6.Value;
				}
			}
			if (constants.ColorConstants.Count > 0)
			{
				foreach (KeyValuePair<ShaderConstantID, Color> kvp7 in constants.ColorConstants.FastEnumerable)
				{
					_colorConstants[kvp7.Key] = kvp7.Value;
				}
			}
			if (constants.MatrixConstants.Count > 0)
			{
				foreach (KeyValuePair<ShaderConstantID, Matrix> kvp8 in constants.MatrixConstants.FastEnumerable)
				{
					_Vector4x4Constants[kvp8.Key] = kvp8.Value;
				}
			}
			if (constants.TextureConstants.Count <= 0)
			{
				return;
			}
			{
				foreach (KeyValuePair<ShaderConstantID, Texture> kvp9 in constants.TextureConstants.FastEnumerable)
				{
					_textureConstants[kvp9.Key] = kvp9.Value;
				}
				return;
			}
		}
		if (constants.BoolConstants.Count > 0)
		{
			foreach (KeyValuePair<ShaderConstantID, bool> kvp10 in constants.BoolConstants.FastEnumerable)
			{
				SetBool(kvp10.Key, kvp10.Value);
			}
		}
		if (constants.IntConstants.Count > 0)
		{
			foreach (KeyValuePair<ShaderConstantID, int> kvp11 in constants.IntConstants.FastEnumerable)
			{
				SetInt(kvp11.Key, kvp11.Value);
			}
		}
		if (constants.FloatConstants.Count > 0)
		{
			foreach (KeyValuePair<ShaderConstantID, float> kvp12 in constants.FloatConstants.FastEnumerable)
			{
				SetFloat(kvp12.Key, kvp12.Value);
			}
		}
		if (constants.Vector2Constants.Count > 0)
		{
			foreach (KeyValuePair<ShaderConstantID, Vector2> kvp13 in constants.Vector2Constants.FastEnumerable)
			{
				SetVector2(kvp13.Key, kvp13.Value);
			}
		}
		if (constants.Vector3Constants.Count > 0)
		{
			foreach (KeyValuePair<ShaderConstantID, Vector3> kvp14 in constants.Vector3Constants.FastEnumerable)
			{
				SetVector3(kvp14.Key, kvp14.Value);
			}
		}
		if (constants.Vector4Constants.Count > 0)
		{
			foreach (KeyValuePair<ShaderConstantID, Vector4> kvp15 in constants.Vector4Constants.FastEnumerable)
			{
				SetVector4(kvp15.Key, kvp15.Value);
			}
		}
		if (constants.ColorConstants.Count > 0)
		{
			foreach (KeyValuePair<ShaderConstantID, Color> kvp16 in constants.ColorConstants.FastEnumerable)
			{
				SetColor(kvp16.Key, kvp16.Value);
			}
		}
		if (constants.MatrixConstants.Count > 0)
		{
			foreach (KeyValuePair<ShaderConstantID, Matrix> kvp17 in constants.MatrixConstants.FastEnumerable)
			{
				SetMatrix(kvp17.Key, kvp17.Value);
			}
		}
		if (constants.TextureConstants.Count <= 0)
		{
			return;
		}
		foreach (KeyValuePair<ShaderConstantID, Texture> kvp18 in constants.TextureConstants.FastEnumerable)
		{
			SetTexture(kvp18.Key, kvp18.Value);
		}
	}

	/// <summary>
	/// Sets the value of the specified shader constant to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public unsafe void SetConstant(ShaderConstant constant, object? value)
	{
		if (constant == null)
		{
			throw new ArgumentNullException("constant");
		}
		switch (constant.Type)
		{
		case ShaderConstantType.Bool:
		{
			bool boolValue = (bool)value;
			if (boolValue != _boolConstants[constant.ID])
			{
				_boolConstants[constant.ID] = boolValue;
				if (!_suppressConstantRefreshing && _nonNullShader == constant.Shader)
				{
					OnCurrentBoolConstantChanged(constant, boolValue);
				}
			}
			break;
		}
		case ShaderConstantType.Int:
		{
			int intValue = (int)value;
			if (intValue != _intConstants[constant.ID])
			{
				_intConstants[constant.ID] = intValue;
				if (!_suppressConstantRefreshing && _nonNullShader == constant.Shader)
				{
					OnCurrentIntConstantChanged(constant, intValue);
				}
			}
			break;
		}
		case ShaderConstantType.Float:
		{
			float floatValue = (float)value;
			if (!floatValue.Equals(_floatConstants[constant.ID]))
			{
				_floatConstants[constant.ID] = floatValue;
				if (!_suppressConstantRefreshing && _nonNullShader == constant.Shader)
				{
					OnCurrentFloatConstantChanged(constant, floatValue);
				}
			}
			break;
		}
		case ShaderConstantType.Vector2:
		{
			Vector2 vector2Value = (Vector2)value;
			if (!vector2Value.Equals(_vector2DConstants[constant.ID]))
			{
				_vector2DConstants[constant.ID] = vector2Value;
				if (!_suppressConstantRefreshing && _nonNullShader == constant.Shader)
				{
					OnCurrentVector2ConstantChanged(constant, vector2Value);
				}
			}
			break;
		}
		case ShaderConstantType.Vector3:
		{
			Vector3 vector3Value = (Vector3)value;
			if (!vector3Value.Equals(_vector3DConstants[constant.ID]))
			{
				_vector3DConstants[constant.ID] = vector3Value;
				if (!_suppressConstantRefreshing && _nonNullShader == constant.Shader)
				{
					OnCurrentVector3ConstantChanged(constant, vector3Value);
				}
			}
			break;
		}
		case ShaderConstantType.Vector4:
		{
			Vector4 vector4Value = (Vector4)value;
			if (!vector4Value.Equals(_vector4DConstants[constant.ID]))
			{
				_vector4DConstants[constant.ID] = vector4Value;
				if (!_suppressConstantRefreshing && _nonNullShader == constant.Shader)
				{
					OnCurrentVector4ConstantChanged(constant, vector4Value);
				}
			}
			break;
		}
		case ShaderConstantType.Color:
		{
			Color colorValue = (Color)value;
			if (!colorValue.Equals(_colorConstants[constant.ID]))
			{
				_colorConstants[constant.ID] = colorValue;
				if (!_suppressConstantRefreshing && _nonNullShader == constant.Shader)
				{
					OnCurrentColorConstantChanged(constant, colorValue);
				}
			}
			break;
		}
		case ShaderConstantType.Matrix:
		{
			Matrix Vector4x4Value = (Matrix)value;
			if (!Vector4x4Value.Equals(_Vector4x4Constants[constant.ID]))
			{
				_Vector4x4Constants[constant.ID] = Vector4x4Value;
				if (!_suppressConstantRefreshing && _nonNullShader == constant.Shader)
				{
					OnCurrentMatrixConstantChanged(constant, &Vector4x4Value);
				}
			}
			break;
		}
		case ShaderConstantType.Texture:
		{
			Texture sampler2DValue = (Texture)value;
			if (sampler2DValue != _textureConstants[constant.ID])
			{
				_textureConstants[constant.ID] = sampler2DValue;
				if (!_suppressConstantRefreshing && _nonNullShader == constant.Shader)
				{
					OnCurrentTextureConstantChanged(constant, sampler2DValue);
				}
			}
			break;
		}
		default:
			throw new InvalidOperationException($"Unknown ShaderConstantType '{constant.Type}'.");
		}
	}

	/// <summary>
	/// Sets the value of the specified shader constant to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetConstant(string constantName, ShaderConstantType constantType, object? value)
	{
		SetConstant(LookupConstantID(constantName, constantType), constantType, value);
	}

	/// <summary>
	/// Sets the value of the specified shader constant to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public unsafe void SetConstant(ShaderConstantID constantID, ShaderConstantType constantType, object? value)
	{
		switch (constantType)
		{
		case ShaderConstantType.Bool:
			SetBool(constantID, (bool)value);
			break;
		case ShaderConstantType.Int:
			SetInt(constantID, (int)value);
			break;
		case ShaderConstantType.Float:
			SetFloat(constantID, (float)value);
			break;
		case ShaderConstantType.Vector2:
			SetVector2(constantID, (Vector2)value);
			break;
		case ShaderConstantType.Vector3:
			SetVector3(constantID, (Vector3)value);
			break;
		case ShaderConstantType.Vector4:
			SetVector4(constantID, (Vector4)value);
			break;
		case ShaderConstantType.Color:
			SetColor(constantID, (Color)value);
			break;
		case ShaderConstantType.Matrix:
		{
			Matrix Vector4x4Value = (Matrix)value;
			SetMatrix(constantID, &Vector4x4Value);
			break;
		}
		case ShaderConstantType.Texture:
			SetTexture(constantID, (Texture)value);
			break;
		default:
			throw new ArgumentException($"Unknown ShaderConstantType '{constantType}'.", "constantType");
		}
	}

	/// <summary>
	/// Gets the current value of the specified shader constant.
	/// This method is slightly faster than specifying the constant by name.
	/// </summary>
	public object? GetConstant(ShaderConstant constant)
	{
		if (constant == null)
		{
			throw new ArgumentNullException("constant");
		}
		return GetConstant(constant.ID, constant.Type);
	}

	/// <summary>
	/// Gets the current value of the specified shader constant.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// </summary>
	public object? GetConstant(string constantName, ShaderConstantType constantType)
	{
		return GetConstant(LookupConstantID(constantName, constantType), constantType);
	}

	/// <summary>
	/// Gets the current value of the specified shader constant.
	/// This method is slightly faster than specifying the constant by name.
	/// </summary>
	public object? GetConstant(ShaderConstantID constantID, ShaderConstantType constantType)
	{
		return constantType switch
		{
			ShaderConstantType.Bool => (object?)GetBool(constantID), 
			ShaderConstantType.Int => GetInt(constantID), 
			ShaderConstantType.Float => GetFloat(constantID), 
			ShaderConstantType.Vector2 => GetVector2(constantID), 
			ShaderConstantType.Vector3 => GetVector3(constantID), 
			ShaderConstantType.Vector4 => GetVector4(constantID), 
			ShaderConstantType.Color => GetColor(constantID), 
			ShaderConstantType.Matrix => GetMatrix(constantID), 
			ShaderConstantType.Texture => GetTexture(constantID), 
			_ => throw new ArgumentException($"Unknown ShaderConstantType '{constantType}'.", "constantType"), 
		};
	}

	/// <summary>
	/// Sets the Bool-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetBool(string constantName, bool value)
	{
		SetBool(LookupConstantID(constantName, ShaderConstantType.Bool), value);
	}

	/// <summary>
	/// Sets the Bool-typed shader constant of the specified ID to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetBool(ShaderConstantID constantID, bool value)
	{
		if (value != _boolConstants[constantID])
		{
			_boolConstants[constantID] = value;
			if (!_suppressConstantRefreshing && _nonNullShader.TryGetConstant(constantID, ShaderConstantType.Bool, out ShaderConstant sc))
			{
				OnCurrentBoolConstantChanged(sc, value);
			}
		}
	}

	/// <summary>
	/// Gets the current value of the Bool-typed shader constant of the specified name.
	/// </summary>
	public bool GetBool(string constantName)
	{
		return _boolConstants[LookupConstantID(constantName, ShaderConstantType.Bool)];
	}

	/// <summary>
	/// Gets the current value of the Bool-typed shader constant of the specified ID.
	/// </summary>
	public bool GetBool(ShaderConstantID constantID)
	{
		return _boolConstants[constantID];
	}

	/// <summary>
	/// Sets the Int-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetInt(string constantName, int value)
	{
		SetInt(LookupConstantID(constantName, ShaderConstantType.Int), value);
	}

	/// <summary>
	/// Sets the Int-typed shader constant of the specified ID to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetInt(ShaderConstantID constantID, int value)
	{
		if (value != _intConstants[constantID])
		{
			_intConstants[constantID] = value;
			if (!_suppressConstantRefreshing && _nonNullShader.TryGetConstant(constantID, ShaderConstantType.Int, out ShaderConstant sc))
			{
				OnCurrentIntConstantChanged(sc, value);
			}
		}
	}

	/// <summary>
	/// Gets the current value of the Int-typed shader constant of the specified name.
	/// </summary>
	public int GetInt(string constantName)
	{
		return _intConstants[LookupConstantID(constantName, ShaderConstantType.Int)];
	}

	/// <summary>
	/// Gets the current value of the Int-typed shader constant of the specified ID.
	/// </summary>
	public int GetInt(ShaderConstantID constantID)
	{
		return _intConstants[constantID];
	}

	/// <summary>
	/// Sets the Float-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetFloat(string constantName, float value)
	{
		SetFloat(LookupConstantID(constantName, ShaderConstantType.Float), value);
	}

	/// <summary>
	/// Sets the Float-typed shader constant of the specified ID to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetFloat(ShaderConstantID constantID, float value)
	{
		if (!value.Equals(_floatConstants[constantID]))
		{
			_floatConstants[constantID] = value;
			if (!_suppressConstantRefreshing && _nonNullShader.TryGetConstant(constantID, ShaderConstantType.Float, out ShaderConstant sc))
			{
				OnCurrentFloatConstantChanged(sc, value);
			}
		}
	}

	/// <summary>
	/// Gets the current value of the Float-typed shader constant of the specified name.
	/// </summary>
	public float GetFloat(string constantName)
	{
		return _floatConstants[LookupConstantID(constantName, ShaderConstantType.Float)];
	}

	/// <summary>
	/// Gets the current value of the Float-typed shader constant of the specified ID.
	/// </summary>
	public float GetFloat(ShaderConstantID constantID)
	{
		return _floatConstants[constantID];
	}

	/// <summary>
	/// Sets the Vector2-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetVector2(string constantName, float x, float y)
	{
		SetVector2(constantName, new Vector2(x, y));
	}

	/// <summary>
	/// Sets the Vector2-typed shader constant of the specified ID to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetVector2(ShaderConstantID constantID, float x, float y)
	{
		SetVector2(constantID, new Vector2(x, y));
	}

	/// <summary>
	/// Sets the Vector2-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetVector2(string constantName, Vector2 value)
	{
		SetVector2(LookupConstantID(constantName, ShaderConstantType.Vector2), value);
	}

	/// <summary>
	/// Sets the Vector2-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetVector2(ShaderConstantID constantID, Vector2 value)
	{
		if (!value.Equals(_vector2DConstants[constantID]))
		{
			_vector2DConstants[constantID] = value;
			if (!_suppressConstantRefreshing && _nonNullShader.TryGetConstant(constantID, ShaderConstantType.Vector2, out ShaderConstant sc))
			{
				OnCurrentVector2ConstantChanged(sc, value);
			}
		}
	}

	/// <summary>
	/// Gets the current value of the Vector2-typed shader constant of the specified name.
	/// </summary>
	public Vector2 GetVector2(string constantName)
	{
		return _vector2DConstants[LookupConstantID(constantName, ShaderConstantType.Vector2)];
	}

	/// <summary>
	/// Gets the current value of the Vector2-typed shader constant of the specified ID.
	/// </summary>
	public Vector2 GetVector2(ShaderConstantID constantID)
	{
		return _vector2DConstants[constantID];
	}

	/// <summary>
	/// Sets the Vector3-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetVector3(string constantName, float x, float y, float z)
	{
		SetVector3(constantName, new Vector3(x, y, z));
	}

	/// <summary>
	/// Sets the Vector3-typed shader constant of the specified ID to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetVector3(ShaderConstantID constantID, float x, float y, float z)
	{
		SetVector3(constantID, new Vector3(x, y, z));
	}

	/// <summary>
	/// Sets the Vector3-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetVector3(string constantName, Vector3 value)
	{
		SetVector3(LookupConstantID(constantName, ShaderConstantType.Vector3), value);
	}

	/// <summary>
	/// Sets the Vector3-typed shader constant of the specified ID to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetVector3(ShaderConstantID constantID, Vector3 value)
	{
		if (!value.Equals(_vector3DConstants[constantID]))
		{
			_vector3DConstants[constantID] = value;
			if (!_suppressConstantRefreshing && _nonNullShader.TryGetConstant(constantID, ShaderConstantType.Vector3, out ShaderConstant sc))
			{
				OnCurrentVector3ConstantChanged(sc, value);
			}
		}
	}

	/// <summary>
	/// Gets the current value of the Vector3-typed shader constant of the specified name.
	/// </summary>
	public Vector3 GetVector3(string constantName)
	{
		return _vector3DConstants[LookupConstantID(constantName, ShaderConstantType.Vector3)];
	}

	/// <summary>
	/// Gets the current value of the Vector3-typed shader constant of the specified ID.
	/// </summary>
	public Vector3 GetVector3(ShaderConstantID constantID)
	{
		return _vector3DConstants[constantID];
	}

	/// <summary>
	/// Sets the Vector4-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetVector4(string constantName, float x, float y, float z, float w)
	{
		SetVector4(constantName, new Vector4(x, y, z, w));
	}

	/// <summary>
	/// Sets the Vector4-typed shader constant of the specified ID to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetVector4(ShaderConstantID constantID, float x, float y, float z, float w)
	{
		SetVector4(constantID, new Vector4(x, y, z, w));
	}

	/// <summary>
	/// Sets the Vector4-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetVector4(string constantName, Vector4 value)
	{
		SetVector4(LookupConstantID(constantName, ShaderConstantType.Vector4), value);
	}

	/// <summary>
	/// Sets the Vector4-typed shader constant of the specified ID to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetVector4(ShaderConstantID constantID, Vector4 value)
	{
		if (!value.Equals(_vector4DConstants[constantID]))
		{
			_vector4DConstants[constantID] = value;
			if (!_suppressConstantRefreshing && _nonNullShader.TryGetConstant(constantID, ShaderConstantType.Vector4, out ShaderConstant sc))
			{
				OnCurrentVector4ConstantChanged(sc, value);
			}
		}
	}

	/// <summary>
	/// Gets the current value of the Vector4-typed shader constant of the specified name.
	/// </summary>
	public Vector4 GetVector4(string constantName)
	{
		return _vector4DConstants[LookupConstantID(constantName, ShaderConstantType.Vector4)];
	}

	/// <summary>
	/// Gets the current value of the Vector4-typed shader constant of the specified ID.
	/// </summary>
	public Vector4 GetVector4(ShaderConstantID constantID)
	{
		return _vector4DConstants[constantID];
	}

	/// <summary>
	/// Sets the Color-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetColor(string constantName, float r, float g, float b, float a = 1f)
	{
		SetColor(constantName, new Color(r, g, b, a));
	}

	/// <summary>
	/// Sets the Color-typed shader constant of the specified ID to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetColor(ShaderConstantID constantID, float r, float g, float b, float a = 1f)
	{
		SetColor(constantID, new Color(r, g, b, a));
	}

	/// <summary>
	/// Sets the Color-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetColor(string constantName, Color value)
	{
		SetColor(LookupConstantID(constantName, ShaderConstantType.Color), value);
	}

	/// <summary>
	/// Sets the Color-typed shader constant of the specified ID to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetColor(ShaderConstantID constantID, Color value)
	{
		if (!value.Equals(_colorConstants[constantID]))
		{
			_colorConstants[constantID] = value;
			if (!_suppressConstantRefreshing && _nonNullShader.TryGetConstant(constantID, ShaderConstantType.Color, out ShaderConstant sc))
			{
				OnCurrentColorConstantChanged(sc, value);
			}
		}
	}

	/// <summary>
	/// Gets the current value of the Color-typed shader constant of the specified name.
	/// </summary>
	public Vector4 GetColor(string constantName)
	{
		return _colorConstants[LookupConstantID(constantName, ShaderConstantType.Color)];
	}

	/// <summary>
	/// Gets the current value of the Color-typed shader constant of the specified ID.
	/// </summary>
	public Vector4 GetColor(ShaderConstantID constantID)
	{
		return _colorConstants[constantID];
	}

	/// <summary>
	/// Sets the Matrix-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	/// <param name="value">This parameter is passed by pointer for performance reasons only. It will not be modified.</param>
	public unsafe void SetMatrix(string constantName, Matrix* value)
	{
		SetMatrix(LookupConstantID(constantName, ShaderConstantType.Matrix), value);
	}

	/// <summary>
	/// Sets the Matrix-typed shader constant of the specified ID to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	/// <param name="value">This parameter is passed by pointer for performance reasons only. It will not be modified.</param>
	public unsafe void SetMatrix(ShaderConstantID constantID, Matrix* value)
	{
		if (!value->Equals(_Vector4x4Constants[constantID]))
		{
			_Vector4x4Constants[constantID] = *value;
			if (!_suppressConstantRefreshing && _nonNullShader.TryGetConstant(constantID, ShaderConstantType.Matrix, out ShaderConstant sc))
			{
				OnCurrentMatrixConstantChanged(sc, value);
			}
		}
	}

	/// <summary>
	/// Sets the Matrix-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public unsafe void SetMatrix(string constantName, Matrix value)
	{
		SetMatrix(constantName, &value);
	}

	/// <summary>
	/// Sets the Matrix-typed shader constant of the specified ID to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public unsafe void SetMatrix(ShaderConstantID constantID, Matrix value)
	{
		SetMatrix(constantID, &value);
	}

	/// <summary>
	/// Gets the current value of the Matrix-typed shader constant of the specified name.
	/// </summary>
	public Matrix GetMatrix(string constantName)
	{
		return _Vector4x4Constants[LookupConstantID(constantName, ShaderConstantType.Matrix)];
	}

	/// <summary>
	/// Gets the current value of the Matrix-typed shader constant of the specified ID.
	/// </summary>
	public Matrix GetMatrix(ShaderConstantID constantID)
	{
		return _Vector4x4Constants[constantID];
	}

	/// <summary>
	/// Sets the Bool-typed shader constant of the specified name to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly slower than using the ShaderConstant object or ShaderConstantID.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetTexture(string constantName, Texture value)
	{
		SetTexture(LookupConstantID(constantName, ShaderConstantType.Texture), value);
	}

	/// <summary>
	/// Sets the Bool-typed shader constant of the specified ID to the specified value.
	/// All shader constants with the same name and type will be updated for all shaders.
	/// This method is slightly faster than specifying the constant by name.
	/// By convention shader constants do not need to be restored after changing.
	/// </summary>
	public void SetTexture(ShaderConstantID constantID, Texture? value)
	{
		if (value != _textureConstants[constantID])
		{
			_textureConstants[constantID] = value;
			if (!_suppressConstantRefreshing && _nonNullShader.TryGetConstant(constantID, ShaderConstantType.Texture, out ShaderConstant sc))
			{
				OnCurrentTextureConstantChanged(sc, value);
			}
		}
	}

	/// <summary>
	/// Gets the current value of the Bool-typed shader constant of the specified name.
	/// </summary>
	public Texture? GetTexture(string constantName)
	{
		return _textureConstants[LookupConstantID(constantName, ShaderConstantType.Texture)];
	}

	/// <summary>
	/// Gets the current value of the Bool-typed shader constant of the specified ID.
	/// </summary>
	public Texture? GetTexture(ShaderConstantID constantID)
	{
		return _textureConstants[constantID];
	}

	/// <summary>
	/// Sets this GraphicsManager's properties and shader constants to match those defined in the specified material.
	/// </summary>
	public void SetToMaterial(IMaterial? material)
	{
		if (material != null)
		{
			Shader newShader = material.Shader;
			if (newShader != Shader)
			{
				_suppressConstantRefreshing = true;
				Shader = material.Shader;
				Texture = material.Texture;
				Color = material.Color;
				if (material.ShaderConstants != null)
				{
					SetConstants(material.ShaderConstants);
				}
				_suppressConstantRefreshing = false;
				RefreshShaderConstants();
			}
			else
			{
				Texture = material.Texture;
				Color = material.Color;
				if (material.ShaderConstants != null)
				{
					SetConstants(material.ShaderConstants);
				}
			}
			TargetBlendMode = material.TargetBlendMode;
		}
		else
		{
			if (Shader != null)
			{
				_suppressConstantRefreshing = true;
				Shader = null;
				Texture = null;
				Color = Color.White;
				_suppressConstantRefreshing = false;
				RefreshShaderConstants();
			}
			else
			{
				Texture = null;
				Color = Color.White;
			}
			TargetBlendMode = TargetBlendMode.AlphaBlend;
		}
	}

	/// <summary>
	/// Transforms the specified Vector3 from world space to screen space using the Projection and View transforms.
	/// </summary>
	public virtual Vector3 WorldPointToScreenPoint(Vector3 point)
	{
		Vector3 ret = Transform.TransformPoint(in point);
		ret.X = (ret.X + 1f) * ((float)CurrentRenderSize.X / 2f);
		ret.Y = (0f - ret.Y + 1f) * ((float)CurrentRenderSize.Y / 2f);
		return ret;
	}

	/// <summary>
	/// Un-transforms the specified Vector3 from screen space to world space using the Projection and View transforms.
	/// </summary>
	public virtual Vector3 ScreenPointToWorldPoint(Vector3 point)
	{
		point.X = point.X / ((float)CurrentRenderSize.X / 2f) - 1f;
		point.Y = 0f - (point.Y / ((float)CurrentRenderSize.Y / 2f) - 1f);
		return Transform.Invert().TransformPoint(in point);
	}

	/// <summary>
	/// Creates a RenderTarget of the specified size.
	/// </summary>
	/// <param name="size">Size of render target.</param>
	/// <param name="depthStencil">Whether the render target should include a depth+stencil buffer.</param>
	/// <param name="mipLevels">The number of mipmap levels to create for the render target.</param>
	public abstract RenderTarget CreateRenderTarget(IntVector2 size, bool depthStencil = false, int mipLevels = 1);

	/// <summary>
	/// If necessary, creates or recreates a RenderTarget whose size matches the specified size.
	/// If a non-null RenderTarget is specified and its size doesn't match the specified size,
	/// it will be destroyed and recreated.
	/// </summary>
	/// <returns>True if the render target was created or updated; false if it was unchanged.</returns>
	public bool UpdateOrCreateRenderTarget([NotNull] ref RenderTarget? rt, IntVector2 size, bool depthStencil = false, int mipLevels = 1)
	{
		if (mipLevels == 0)
		{
			mipLevels = TextureData.CalculateMaxMipmapLevels(size);
		}
		if (rt == null || rt.HasDepthStencil != depthStencil)
		{
			rt?.Dispose();
			rt = CreateRenderTarget(size, depthStencil, mipLevels);
			return true;
		}
		if (rt.ActualSize != size || rt.MipLevels != mipLevels)
		{
			rt.Resize(size, mipLevels, keepData: false);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Creates a RenderTarget whose size matches the current viewport size.
	/// </summary>
	public RenderTarget CreateFullViewportRenderTarget(float scale = 1f, bool depthStencil = false, int mipLevels = 1)
	{
		IntVector2 size = (IntVector2)ILSpyHelper_AsRefReadOnly((Vector2)CurrentViewportSize * scale);
		size.X = Mathx.Max(size.X, 1);
		size.Y = Mathx.Max(size.Y, 1);
		return CreateRenderTarget(size, depthStencil, mipLevels);
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// If necessary, creates or recreates a RenderTarget whose size matches the current viewport size.
	/// If a non-null RenderTarget is specified and its size doesn't match the current viewport size,
	/// it will be destroyed and recreated.
	/// </summary>
	/// <returns>True if the render target was created or updated; false if it was unchanged.</returns>
	public bool UpdateOrCreateFullViewportRenderTarget([NotNull] ref RenderTarget? rt, float scale = 1f, bool depthStencil = false, int mipLevels = 1)
	{
		IntVector2 size = (IntVector2)ILSpyHelper_AsRefReadOnly((Vector2)CurrentViewportSize * scale);
		size.X = Mathx.Max(size.X, 1);
		size.Y = Mathx.Max(size.Y, 1);
		return UpdateOrCreateRenderTarget(ref rt, size, depthStencil, mipLevels);
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Creates a new GraphicsArray of the specified size.
	/// </summary>
	/// <param name="size">The number of primitives that the array can hold without resizing.</param>
	/// <param name="perfMode">Specifies how modifications to the GraphicsArray should be optimized. This cannot be Immutable with this overload of CreateGraphicsArray().</param>
	public abstract GraphicsArray<T> CreateGraphicsArray<T>(int size, PerformanceMode perfMode) where T : unmanaged;

	/// <summary>
	/// Creates a new GraphicsArray with the specified initial data.
	/// </summary>
	/// <param name="initData">The initial data to store in the GraphicsArray.</param>
	/// <param name="perfMode">Specifies how modifications to the GraphicsArray should be optimized.</param>
	public abstract GraphicsArray<T> CreateGraphicsArray<T>(T[] initData, PerformanceMode perfMode) where T : unmanaged;

	/// <summary>
	/// Returns a TextureData object containing the contents of the screen at the end of the previous frame.
	/// </summary>
	public abstract TextureData GetLastFrameScreenShot();

	/// <summary>
	/// Asynchronously returns a TextureData object containing the contents of the screen at the end of the current frame.
	/// This method is asynchronous because it will wait to take the screenshot until after the current frame has finished rendering.
	/// </summary>
	public abstract Task<TextureData> GetEndOfFrameScreenShot();

	/// <summary>
	/// Returns a rectangle approximating the game-relative viewable area according to the current Transform and Clipper.
	/// </summary>
	public Rect GetCurrentViewRect()
	{
		Vector2 renderSize = CurrentRenderSize;
		Rect screenRect = Clipper.GetValueOrDefault(new IntRect(in IntVector2.Zero, CurrentRenderSize));
		Vector2 screenRectScale = 2f / renderSize;
		screenRect.Location = screenRectScale * screenRect.Location - Vector2.One;
		screenRect.Size = screenRectScale * screenRect.Size;
		return Transform.Invert().TransformRect(in screenRect);
	}

	/// <summary>
	/// Copies the entire contents of the back buffer to the specified RenderTarget.
	/// The copy is done entirely on the GPU and is thus very fast.
	/// </summary>
	/// <param name="target">The RenderTarget to which the back buffer should be copied. The size of the RenderTarget must be at least the size of the back buffer.</param>
	public void CopyBackBufferTo(RenderTarget target, bool copyRgba = true, bool copyDepthStencil = false)
	{
		CopyBackBufferTo(target, new IntRect(in IntVector2.Zero, Window.Size), IntVector2.Zero, copyRgba, copyDepthStencil);
	}

	/// <summary>
	/// Copies a rectangular portion of the back buffer to the specified RenderTarget.
	/// The copy is done entirely on the GPU and is thus very fast.
	/// </summary>
	/// <param name="target">The RenderTarget to which the back buffer should be copied. The size of the RenderTarget must be at least 'sourceRect.Size + destLoc'.</param>
	/// <param name="sourceRect">The rectangular portion of the back buffer to copy.</param>
	/// <param name="destLoc">The location on the RenderTarget to which the upper-left location of the source rectangle of the back buffer will be copied.</param>
	/// <param name="copyRgba">If true, the contents of the RGBA back buffer will be copied to the RenderTarget's RGBA buffer.</param>
	/// <param name="copyDepthStencil">If true, the contents of the back depth/stencil buffer will be copied to the RenderTarget's depth/stencil buffer.</param>
	public abstract void CopyBackBufferTo(RenderTarget target, IntRect sourceRect, IntVector2 destLoc, bool copyRgba = true, bool copyDepthStencil = false);

	/// <summary>
	/// Returns the debug text to be printed by the Director.
	/// </summary>
	public abstract string GetDebugText();

	/// <summary>
	/// Returns the ShaderConstantID for the constant of the specified name and type.
	/// Used by the methods that get or set shader constants by name.
	/// By default, throws if no loaded shader has a constant of the specified name and type.
	/// </summary>
	protected virtual ShaderConstantID LookupConstantID(string constantName, ShaderConstantType constantType)
	{
		return ShaderConstantID.Lookup(constantName, constantType);
	}

	/// <summary>
	/// Calls OnCurrent*ConstantChanged for each constant on the specified shader.
	/// </summary>
	protected unsafe void RefreshShaderConstants()
	{
		IReadOnlyList<ShaderConstant> constants = _nonNullShader.Constants;
		int count = constants.Count;
		for (int i = 0; i < count; i++)
		{
			ShaderConstant sc = constants[i];
			switch (sc.Type)
			{
			case ShaderConstantType.Bool:
				OnCurrentBoolConstantChanged(sc, _boolConstants[sc.ID]);
				break;
			case ShaderConstantType.Int:
				OnCurrentIntConstantChanged(sc, _intConstants[sc.ID]);
				break;
			case ShaderConstantType.Float:
				OnCurrentFloatConstantChanged(sc, _floatConstants[sc.ID]);
				break;
			case ShaderConstantType.Vector2:
				OnCurrentVector2ConstantChanged(sc, _vector2DConstants[sc.ID]);
				break;
			case ShaderConstantType.Vector3:
				OnCurrentVector3ConstantChanged(sc, _vector3DConstants[sc.ID]);
				break;
			case ShaderConstantType.Vector4:
				OnCurrentVector4ConstantChanged(sc, _vector4DConstants[sc.ID]);
				break;
			case ShaderConstantType.Color:
				OnCurrentColorConstantChanged(sc, _colorConstants[sc.ID]);
				break;
			case ShaderConstantType.Matrix:
			{
				Matrix Vector4x4 = _Vector4x4Constants[sc.ID];
				OnCurrentMatrixConstantChanged(sc, &Vector4x4);
				break;
			}
			case ShaderConstantType.Texture:
				OnCurrentTextureConstantChanged(sc, _textureConstants[sc.ID]);
				break;
			default:
				throw new InvalidOperationException($"Unknown ShaderConstantType '{sc.Type}'.");
			}
		}
	}

	/// <summary>
	/// Called when a RenderState property is changed.
	/// </summary>
	protected abstract void OnStateChanged(RenderStateProperty changedProperty);

	/// <summary>
	/// Called when the current value of an active shader constant is changed.
	/// </summary>
	protected abstract void OnCurrentBoolConstantChanged(ShaderConstant curConstant, bool value);

	/// <summary>
	/// Called when the current value of an active shader constant is changed.
	/// </summary>
	protected abstract void OnCurrentIntConstantChanged(ShaderConstant curConstant, int value);

	/// <summary>
	/// Called when the current value of an active shader constant is changed.
	/// </summary>
	protected abstract void OnCurrentFloatConstantChanged(ShaderConstant curConstant, float value);

	/// <summary>
	/// Called when the current value of an active shader constant is changed.
	/// </summary>
	protected abstract void OnCurrentVector2ConstantChanged(ShaderConstant curConstant, Vector2 value);

	/// <summary>
	/// Called when the current value of an active shader constant is changed.
	/// </summary>
	protected abstract void OnCurrentVector3ConstantChanged(ShaderConstant curConstant, Vector3 value);

	/// <summary>
	/// Called when the current value of an active shader constant is changed.
	/// </summary>
	protected abstract void OnCurrentVector4ConstantChanged(ShaderConstant curConstant, Vector4 value);

	/// <summary>
	/// Called when the current value of an active shader constant is changed.
	/// </summary>
	protected abstract void OnCurrentColorConstantChanged(ShaderConstant curConstant, Color value);

	/// <summary>
	/// Called when the current value of an active shader constant is changed.
	/// </summary>
	protected unsafe abstract void OnCurrentMatrixConstantChanged(ShaderConstant curConstant, Matrix* value);

	/// <summary>
	/// Called when the current value of an active shader constant is changed.
	/// </summary>
	protected abstract void OnCurrentTextureConstantChanged(ShaderConstant curConstant, Texture? value);
}
