using System;
using System.Collections;
using System.Collections.Generic;

namespace Halfling.Physics2D.Dynamics.Contacts;

/// <summary>
/// Head of a circular doubly linked list.
/// </summary>
public class ContactListHead : Contact, IEnumerable<Contact>, IEnumerable
{
	private struct ContactEnumerator : IEnumerator<Contact>, IEnumerator, IDisposable
	{
		private ContactListHead _head;

		private Contact _current;

		public Contact Current => _current;

		object IEnumerator.Current => _current;

		public ContactEnumerator(ContactListHead contact)
		{
			_head = contact;
			_current = _head;
		}

		public void Reset()
		{
			_current = _head;
		}

		public bool MoveNext()
		{
			_current = _current.Next;
			return _current != _head;
		}

		public void Dispose()
		{
			_head = null;
			_current = null;
		}
	}

	internal ContactListHead()
		: base(null, 0, null, 0)
	{
		Prev = this;
		Next = this;
	}

	IEnumerator<Contact> IEnumerable<Contact>.GetEnumerator()
	{
		return new ContactEnumerator(this);
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return new ContactEnumerator(this);
	}
}
